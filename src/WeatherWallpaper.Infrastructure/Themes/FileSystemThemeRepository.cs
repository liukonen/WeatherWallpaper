using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using WeatherWallpaper.Contracts.Abstractions;
using WeatherWallpaper.Contracts.Domain;

namespace WeatherWallpaper.Infrastructure.Themes
{
    public sealed class FileSystemThemeRepository : IThemeRepository
    {
        private const string ConfigFileName = "config.yml";
        private const string DefaultThemeId = "default";
        private const string ActiveThemeSetting = "Theme.Active";
        private static readonly byte[] PlaceholderPng = Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+/pyoAAAAASUVORK5CYII=");
        private readonly IAppSettings _settings;
        private readonly ThemeConfigParser _parser;
        private ThemeCatalog? _catalog;

        public FileSystemThemeRepository(string themesRoot, IAppSettings settings, ThemeConfigParser? parser = null)
        {
            if (string.IsNullOrWhiteSpace(themesRoot)) throw new ArgumentException("Themes root is required.", nameof(themesRoot));
            ThemesRoot = Path.GetFullPath(themesRoot);
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _parser = parser ?? new ThemeConfigParser();
            Directory.CreateDirectory(ThemesRoot);
            EnsureDefaultTheme();
            RefreshCatalog();
        }

        public string ThemesRoot { get; }
        public ThemeCatalog Catalog => Volatile.Read(ref _catalog) ?? throw new InvalidOperationException("Theme catalog is not initialized.");
        public ThemeManifest DefaultTheme => Catalog.DefaultTheme;
        public ThemeManifest ActiveTheme => Catalog.ActiveTheme;
        public IReadOnlyList<ThemeManifest> Themes => Catalog.Themes.Values.OrderBy(theme => theme.DisplayName).ToArray();

        public void RefreshCatalog()
        {
            var manifests = new Dictionary<string, ThemeManifest>(StringComparer.OrdinalIgnoreCase);
            foreach (var directory in Directory.EnumerateDirectories(ThemesRoot))
            {
                var configPath = Path.Combine(directory, ConfigFileName);
                if (!File.Exists(configPath)) continue;
                try
                {
                    var manifest = _parser.Parse(File.ReadAllText(configPath));
                    if (!string.Equals(Path.GetFileName(directory), manifest.Id, StringComparison.OrdinalIgnoreCase)) continue;
                    ThemeConfigParser.ValidateAssets(manifest, directory);
                    manifests[manifest.Id] = manifest;
                }
                catch (Exception exception) when (exception is InvalidDataException || exception is IOException || exception is YamlDotNet.Core.YamlException)
                {
                    // Invalid or incomplete theme folders are excluded; the default remains usable.
                }
            }

            if (!manifests.ContainsKey(DefaultThemeId))
                throw new InvalidDataException("The " + DefaultThemeId + " theme is missing or invalid.");

            var configuredActive = _settings.Get(ActiveThemeSetting);
            var active = configuredActive != null && manifests.ContainsKey(configuredActive) ? configuredActive : DefaultThemeId;
            var catalog = new ThemeCatalog(manifests, DefaultThemeId, active);
            Interlocked.Exchange(ref _catalog, catalog);
            if (!string.Equals(configuredActive, active, StringComparison.OrdinalIgnoreCase))
                _settings.Set(ActiveThemeSetting, active);
        }

        public string GetAssetPath(ThemeManifest theme, string relativePath)
        {
            var directory = GetThemeDirectory(theme.Id);
            var fullPath = ThemeConfigParser.ResolveAssetPath(directory, relativePath);
            if (!File.Exists(fullPath)) throw new FileNotFoundException("Theme image is missing.", fullPath);
            return fullPath;
        }

        public void SetActive(string themeId)
        {
            if (!Catalog.Themes.ContainsKey(themeId)) throw new KeyNotFoundException("Theme is not installed: " + themeId);
            _settings.Set(ActiveThemeSetting, themeId);
            RefreshCatalog();
        }

        public void SetSlotImage(ThemeSlotKey key, string sourceImagePath)
        {
            var extension = ValidateImage(sourceImagePath);
            var customId = "custom";
            var customDirectory = GetThemeDirectory(customId);
            var slots = new Dictionary<ThemeSlotKey, string>();
            var fallbacks = new Dictionary<ThemeSlotKey, ThemeSlotKey[]>();
            var existing = ReadCustomTheme(customDirectory);
            if (existing != null)
                CopyThemeDefinition(existing, slots, fallbacks);
            else
                CopyActiveTheme(customDirectory, slots, fallbacks);

            var targetRelative = "images/" + key.ToString().Replace('/', '-') + extension.ToLowerInvariant();
            var targetPath = ThemeConfigParser.ResolveAssetPath(customDirectory, targetRelative);
            Directory.CreateDirectory(Path.GetDirectoryName(targetPath));
            File.Copy(sourceImagePath, targetPath, true);
            slots[key] = targetRelative;

            var manifest = new ThemeManifest(customId, "Custom", slots, fallbacks);
            var temporary = Path.Combine(customDirectory, "config.yml.tmp");
            try
            {
                File.WriteAllText(temporary, _parser.Serialize(manifest));
                var configPath = Path.Combine(customDirectory, ConfigFileName);
                if (File.Exists(configPath)) File.Replace(temporary, configPath, null);
                else File.Move(temporary, configPath);
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
            _settings.Set(ActiveThemeSetting, customId);
            RefreshCatalog();
        }

        private static string ValidateImage(string sourceImagePath)
        {
            if (string.IsNullOrWhiteSpace(sourceImagePath) || !File.Exists(sourceImagePath))
                throw new FileNotFoundException("The selected theme image was not found.", sourceImagePath);
            var extension = Path.GetExtension(sourceImagePath);
            if (!ZipThemeImporter.AllowedImageExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
                throw new InvalidDataException("Selected theme image must be PNG, JPEG, BMP, or GIF.");
            if (new FileInfo(sourceImagePath).Length > ZipThemeImporter.MaximumEntryBytes)
                throw new InvalidDataException("Selected theme image exceeds the supported size.");
            ThemeImageValidator.Validate(sourceImagePath);
            return extension;
        }

        private ThemeManifest? ReadCustomTheme(string customDirectory)
        {
            var configPath = Path.Combine(customDirectory, ConfigFileName);
            return Directory.Exists(customDirectory) && File.Exists(configPath)
                ? _parser.Parse(File.ReadAllText(configPath))
                : null;
        }

        private static void CopyThemeDefinition(ThemeManifest manifest,
            IDictionary<ThemeSlotKey, string> slots, IDictionary<ThemeSlotKey, ThemeSlotKey[]> fallbacks)
        {
            foreach (var slot in manifest.Slots) slots[slot.Key] = slot.Value;
            foreach (var fallback in manifest.Fallbacks) fallbacks[fallback.Key] = fallback.Value.ToArray();
        }

        private void CopyActiveTheme(string customDirectory,
            IDictionary<ThemeSlotKey, string> slots, IDictionary<ThemeSlotKey, ThemeSlotKey[]> fallbacks)
        {
            Directory.CreateDirectory(Path.Combine(customDirectory, "images"));
            var sourceTheme = ActiveTheme;
            foreach (var slot in sourceTheme.Slots)
            {
                var relative = slot.Value;
                var destination = ThemeConfigParser.ResolveAssetPath(customDirectory, relative);
                Directory.CreateDirectory(Path.GetDirectoryName(destination));
                File.Copy(GetAssetPath(sourceTheme, relative), destination, true);
                slots[slot.Key] = relative;
            }
            foreach (var fallback in sourceTheme.Fallbacks) fallbacks[fallback.Key] = fallback.Value.ToArray();
        }

        public bool Unload(string themeId)
        {
            if (string.Equals(themeId, DefaultThemeId, StringComparison.OrdinalIgnoreCase)) return false;
            var catalog = Catalog;
            if (!catalog.Themes.ContainsKey(themeId)) return false;
            if (string.Equals(catalog.ActiveThemeId, themeId, StringComparison.OrdinalIgnoreCase))
            {
                _settings.Set(ActiveThemeSetting, DefaultThemeId);
                RefreshCatalog();
            }

            var directory = GetThemeDirectory(themeId);
            if (!Directory.Exists(directory)) return false;
            var tombstone = Path.Combine(ThemesRoot, ".unload-" + Guid.NewGuid().ToString("N"));
            Directory.Move(directory, tombstone);
            RefreshCatalog();
            try { Directory.Delete(tombstone, true); }
            catch (IOException) { /* Snapshot wallpaper files are outside the theme tree; retry is safe later. */ }
            catch (UnauthorizedAccessException) { /* Keep the renamed folder out of the active catalog. */ }
            return true;
        }

        public void EnsureDefaultTheme()
        {
            var directory = GetThemeDirectory(DefaultThemeId);
            EnsureDefaultImages(directory);
            if (HasValidDefaultManifest(directory)) return;

            WriteDefaultManifest(directory);
        }

        private static void EnsureDefaultImages(string directory)
        {
            var imageDirectory = Path.Combine(directory, "images");
            Directory.CreateDirectory(imageDirectory);
            foreach (var file in new[] { "day.png", "night.png" })
            {
                var path = Path.Combine(imageDirectory, file);
                if (!IsValidImage(path)) File.WriteAllBytes(path, PlaceholderPng);
            }
        }

        private static bool IsValidImage(string path)
        {
            if (!File.Exists(path)) return false;
            try
            {
                ThemeImageValidator.Validate(path);
                return true;
            }
            catch (InvalidDataException) { return false; }
        }

        private bool HasValidDefaultManifest(string directory)
        {
            var configPath = Path.Combine(directory, ConfigFileName);
            if (!File.Exists(configPath)) return false;
            try
            {
                var existing = _parser.Parse(File.ReadAllText(configPath));
                ThemeConfigParser.ValidateAssets(existing, directory);
                return string.Equals(existing.Id, DefaultThemeId, StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception exception) when (exception is InvalidDataException || exception is IOException || exception is YamlDotNet.Core.YamlException)
            {
                // Rebuild a damaged built-in default manifest from the guaranteed placeholders.
                return false;
            }
        }

        private void WriteDefaultManifest(string directory)
        {
            var configPath = Path.Combine(directory, ConfigFileName);
            var slots = new Dictionary<ThemeSlotKey, string>
            {
                [ThemeSlotKey.ForDayNight(DayPeriod.Day)] = "images/day.png",
                [ThemeSlotKey.ForDayNight(DayPeriod.Night)] = "images/night.png"
            };
            var fallbacks = new Dictionary<ThemeSlotKey, ThemeSlotKey[]>();
            foreach (WeatherCondition condition in Enum.GetValues(typeof(WeatherCondition)))
            {
                if (condition == WeatherCondition.Unknown) continue;
                foreach (DayPeriod period in Enum.GetValues(typeof(DayPeriod)))
                    fallbacks[ThemeSlotKey.ForWeather(condition, period)] = new[] { ThemeSlotKey.ForDayNight(period) };
            }
            File.WriteAllText(configPath, _parser.Serialize(new ThemeManifest(DefaultThemeId, "Default", slots, fallbacks)));
        }

        internal string GetThemeDirectory(string themeId)
        {
            if (string.IsNullOrWhiteSpace(themeId) || themeId.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                themeId.Contains("..") || themeId.Contains("/") || themeId.Contains("\\"))
                throw new InvalidDataException("Invalid theme id.");
            var root = ThemesRoot.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            var full = Path.GetFullPath(Path.Combine(root, themeId));
            if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Theme id escaped the themes root.");
            return full;
        }
    }
}
