using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using WeatherWallpaper.Contracts.Domain;

namespace WeatherWallpaper.Infrastructure.Themes
{
    /// <summary>Converts legacy theme.xml/loose-image directories to installed config.yml themes.</summary>
    public sealed class LegacyThemeImporter
    {
        public const int MaximumLegacyArchiveBytes = 512 * 1024 * 1024;
        public const int MaximumLegacyEntryBytes = 64 * 1024 * 1024;
        public const int MaximumLegacyExpandedBytes = 512 * 1024 * 1024;
        public const int MaximumLegacyEntries = 1024;
        private readonly FileSystemThemeRepository _repository;
        private readonly ThemeConfigParser _parser;

        public LegacyThemeImporter(FileSystemThemeRepository repository, ThemeConfigParser? parser = null)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _parser = parser ?? new ThemeConfigParser();
        }

        public ThemeManifest ImportLegacyDirectory(string legacyDirectory, string themeId, string displayName)
        {
            if (!Directory.Exists(legacyDirectory)) throw new DirectoryNotFoundException(legacyDirectory);
            var staging = Path.Combine(_repository.ThemesRoot, ".legacy-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(staging, "images"));
            try
            {
                var slots = new Dictionary<ThemeSlotKey, string>();
                var copiedFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var budget = new LegacyCopyBudget();
                var baseDirectory = Path.GetFullPath(legacyDirectory).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                var xmlPath = Path.Combine(legacyDirectory, "theme.xml");

                if (File.Exists(xmlPath))
                    ImportThemeXml(xmlPath, baseDirectory, staging, copiedFiles, budget, slots);
                else
                    ImportLooseImages(baseDirectory, staging, copiedFiles, budget, slots);

                EnsureBasePeriodSlots(staging, slots);
                var manifest = new ThemeManifest(themeId, displayName, slots, BuildFallbacks());
                var config = _parser.Serialize(manifest);
                manifest = _parser.Parse(config);
                File.WriteAllText(Path.Combine(staging, "config.yml"), config);
                ThemeConfigParser.ValidateAssets(manifest, staging);

                var destination = _repository.GetThemeDirectory(manifest.Id);
                if (Directory.Exists(destination)) throw new IOException("A theme with this id is already installed.");
                Directory.Move(staging, destination);
                _repository.RefreshCatalog();
                return manifest;
            }
            finally
            {
                if (Directory.Exists(staging)) Directory.Delete(staging, true);
            }
        }

        public ThemeManifest ImportLegacyArchive(string archivePath, string themeId, string displayName)
        {
            var archiveInfo = new FileInfo(archivePath);
            if (!archiveInfo.Exists) throw new FileNotFoundException("Legacy theme archive was not found.", archivePath);
            ValidateArchiveSize(archiveInfo.Length);

            var staging = Path.Combine(_repository.ThemesRoot, ".legacy-archive-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(staging);
            try
            {
                ExtractLegacyArchive(archivePath, staging);
                return ImportLegacyDirectory(staging, themeId, displayName);
            }
            finally
            {
                if (Directory.Exists(staging)) Directory.Delete(staging, true);
            }
        }

        private static void ExtractLegacyArchive(string archivePath, string staging)
        {
            using (var file = File.OpenRead(archivePath))
            using (var archive = new ZipArchive(file, ZipArchiveMode.Read, false))
            {
                if (archive.Entries.Count == 0 || archive.Entries.Count > MaximumLegacyEntries)
                    throw new InvalidDataException("Legacy archive has an invalid number of entries.");
                long expanded = 0;
                foreach (var entry in archive.Entries)
                    expanded = ExtractLegacyEntry(entry, staging, expanded);
            }
        }

        private static long ExtractLegacyEntry(ZipArchiveEntry entry, string staging, long expanded)
        {
            var path = SafeLegacyArchivePath(staging, entry.FullName);
            if (((entry.ExternalAttributes >> 16) & 0xF000) == 0xA000)
                throw new InvalidDataException("Symbolic links are not allowed in legacy themes.");
            if (entry.FullName.EndsWith("/", StringComparison.Ordinal))
            {
                Directory.CreateDirectory(path);
                return expanded;
            }

            var isXml = string.Equals(entry.FullName, "theme.xml", StringComparison.OrdinalIgnoreCase);
            if (!isXml && !ZipThemeImporter.AllowedImageExtensions.Contains(Path.GetExtension(entry.FullName), StringComparer.OrdinalIgnoreCase))
                throw new InvalidDataException("Legacy archive may contain only theme.xml and image files.");
            var limit = isXml ? 4 * 1024 * 1024 : MaximumLegacyEntryBytes;
            if (entry.Length > limit || expanded + entry.Length > MaximumLegacyExpandedBytes)
                throw new InvalidDataException("Legacy archive exceeds an entry or expanded-size limit.");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            expanded += CopyBounded(entry, path, limit);
            if (expanded > MaximumLegacyExpandedBytes)
                throw new InvalidDataException("Legacy archive exceeds the expanded-size limit.");
            return expanded;
        }

        public static void ValidateArchiveSize(long compressedSize)
        {
            if (compressedSize < 0 || compressedSize > MaximumLegacyArchiveBytes)
                throw new InvalidDataException("Legacy theme archive exceeds the compressed-size limit.");
        }

        private static void ImportThemeXml(string xmlPath, string sourceRoot, string staging,
            ISet<string> copiedFiles, LegacyCopyBudget budget, IDictionary<ThemeSlotKey, string> slots)
        {
            var xmlSettings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 1024 * 1024 };
            using (var reader = XmlReader.Create(xmlPath, xmlSettings))
            {
                var document = XDocument.Load(reader, LoadOptions.None);
                var elements = document.Root?.Elements() ?? Enumerable.Empty<XElement>();
                foreach (var element in elements)
                {
                    budget.CountEntry();
                    var path = element.Value?.Trim();
                    var key = ParseLegacySlot(element.Name.LocalName);
                    if (path == null || !key.HasValue || string.IsNullOrWhiteSpace(path)) continue;
                    var asset = CopyLegacyAsset(path, sourceRoot, staging, copiedFiles, budget);
                    if (asset != null) slots[key.Value] = asset;
                }
            }
        }

        private static void ImportLooseImages(string sourceRoot, string staging, ISet<string> copiedFiles,
            LegacyCopyBudget budget, IDictionary<ThemeSlotKey, string> slots)
        {
            foreach (var file in Directory.EnumerateFiles(sourceRoot, "*", SearchOption.TopDirectoryOnly))
            {
                budget.CountEntry();
                var relative = file.Substring(sourceRoot.Length).Replace(Path.DirectorySeparatorChar, '/');
                var key = ParseLegacySlot(Path.GetFileNameWithoutExtension(file) ?? string.Empty);
                if (!key.HasValue) continue;
                var asset = CopyLegacyAsset(relative, sourceRoot, staging, copiedFiles, budget);
                if (asset != null) slots[key.Value] = asset;
            }
        }

        private static string? CopyLegacyAsset(string sourceRelativePath, string sourceRoot, string staging,
            ISet<string> copied, LegacyCopyBudget budget)
        {
            var normalized = sourceRelativePath.Replace('\\', '/');
            if (Path.IsPathRooted(sourceRelativePath) || normalized.Contains(":") || normalized.Split('/').Any(segment => segment == ".." || segment == "."))
                return null;
            var source = Path.GetFullPath(Path.Combine(sourceRoot, normalized.Replace('/', Path.DirectorySeparatorChar)));
            if (!source.StartsWith(sourceRoot, StringComparison.OrdinalIgnoreCase) || !File.Exists(source)) return null;
            if ((File.GetAttributes(source) & FileAttributes.ReparsePoint) != 0) return null;
            var fileSize = new FileInfo(source).Length;
            if (fileSize > MaximumLegacyEntryBytes) return null;
            if (!ZipThemeImporter.AllowedImageExtensions.Contains(Path.GetExtension(source), StringComparer.OrdinalIgnoreCase)) return null;
            ThemeImageValidator.Validate(source);
            budget.RecordFile(fileSize);

            var fileName = Path.GetFileName(source);
            var destinationName = fileName;
            var suffix = 1;
            while (!copied.Add(destinationName))
                destinationName = Path.GetFileNameWithoutExtension(fileName) + "-" + suffix++ + Path.GetExtension(fileName);
            var relativeDestination = "images/" + destinationName;
            File.Copy(source, Path.Combine(staging, "images", destinationName));
            return relativeDestination;
        }

        private static string SafeLegacyArchivePath(string root, string entryName)
        {
            if (string.IsNullOrWhiteSpace(entryName) || entryName.Contains("\\") || entryName.Contains(":") ||
                entryName.StartsWith("/", StringComparison.Ordinal))
                throw new InvalidDataException("Legacy archive contains an unsafe path.");
            var trimmed = entryName.EndsWith("/", StringComparison.Ordinal) ? entryName.Substring(0, entryName.Length - 1) : entryName;
            if (trimmed.Split('/').Any(part => string.IsNullOrWhiteSpace(part) || part == "." || part == ".."))
                throw new InvalidDataException("Legacy archive contains a parent or empty path segment.");
            var rootPath = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            var full = Path.GetFullPath(Path.Combine(rootPath, entryName.Replace('/', Path.DirectorySeparatorChar)));
            if (!full.StartsWith(rootPath, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Legacy archive path escaped its staging directory.");
            return full;
        }

        private static int CopyBounded(ZipArchiveEntry entry, string path, int limit)
        {
            using (var input = entry.Open())
            using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                var buffer = new byte[81920];
                var copied = 0;
                int read;
                while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                {
                    copied += read;
                    if (copied > limit) throw new InvalidDataException("Legacy archive entry expanded beyond its size limit.");
                    output.Write(buffer, 0, read);
                }
                return copied;
            }
        }

        private void EnsureBasePeriodSlots(string staging, IDictionary<ThemeSlotKey, string> slots)
        {
            var defaultTheme = _repository.DefaultTheme;
            foreach (var period in Enum.GetValues(typeof(DayPeriod)).Cast<DayPeriod>())
            {
                var baseKey = ThemeSlotKey.ForDayNight(period);
                if (!slots.ContainsKey(baseKey))
                {
                    var clearKey = ThemeSlotKey.ForWeather(WeatherCondition.Clear, period);
                    if (slots.TryGetValue(clearKey, out var clearAsset))
                    {
                        slots[baseKey] = clearAsset;
                        continue;
                    }
                    var defaultRelative = defaultTheme.Slots[baseKey];
                    var extension = Path.GetExtension(defaultRelative);
                    var newRelative = "images/placeholder-" + period.ToString().ToLowerInvariant() + extension;
                    File.Copy(_repository.GetAssetPath(defaultTheme, defaultRelative), Path.Combine(staging, newRelative.Replace('/', Path.DirectorySeparatorChar)));
                    slots[baseKey] = newRelative;
                }
            }
        }

        private static ThemeSlotKey? ParseLegacySlot(string key)
        {
            var lower = key.ToLowerInvariant().Replace('_', '-');
            var parts = lower.Split('-');
            if (parts.Length < 2) return null;
            DayPeriod? period;
            if (parts[0] == "day") period = DayPeriod.Day;
            else if (parts[0] == "night") period = DayPeriod.Night;
            else period = null;
            if (!period.HasValue) return null;
            if (parts.Length == 2 && parts[1] == "daynight") return ThemeSlotKey.ForDayNight(period.Value);
            var conditionText = string.Concat(parts.Skip(1));
            if (Enum.TryParse(conditionText, true, out WeatherCondition condition) && condition != WeatherCondition.Unknown)
                return ThemeSlotKey.ForWeather(condition, period.Value);
            return null;
        }

        private static IDictionary<ThemeSlotKey, ThemeSlotKey[]> BuildFallbacks()
        {
            var fallback = new Dictionary<ThemeSlotKey, ThemeSlotKey[]>();
            foreach (WeatherCondition condition in Enum.GetValues(typeof(WeatherCondition)))
            {
                if (condition == WeatherCondition.Unknown) continue;
                foreach (DayPeriod period in Enum.GetValues(typeof(DayPeriod)))
                    fallback[ThemeSlotKey.ForWeather(condition, period)] = new[] { ThemeSlotKey.ForDayNight(period) };
            }
            return fallback;
        }

        private sealed class LegacyCopyBudget
        {
            private int _entries;
            private long _bytes;

            internal void CountEntry()
            {
                if (++_entries > MaximumLegacyEntries)
                    throw new InvalidDataException("Legacy theme has too many entries.");
            }

            internal void RecordFile(long size)
            {
                _bytes += size;
                if (_bytes > MaximumLegacyExpandedBytes)
                    throw new InvalidDataException("Legacy theme exceeds the expanded-size limit.");
            }
        }
    }
}
