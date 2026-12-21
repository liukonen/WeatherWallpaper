using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;
using WeatherWallpaper.Contracts.Domain;

namespace WeatherWallpaper.Infrastructure.Themes
{
    public sealed class ThemeConfigParser
    {
        private readonly IDeserializer _deserializer = new DeserializerBuilder()
            .WithNamingConvention(CamelCaseNamingConvention.Instance)
            .Build();
        private readonly ISerializer _serializer = new SerializerBuilder()
            .WithNamingConvention(CamelCaseNamingConvention.Instance)
            .Build();

        public ThemeManifest Parse(string yaml)
        {
            if (string.IsNullOrWhiteSpace(yaml)) throw new InvalidDataException("config.yml is empty.");
            ThemeConfigDto dto;
            try { dto = _deserializer.Deserialize<ThemeConfigDto>(yaml); }
            catch (YamlDotNet.Core.YamlException exception) { throw new InvalidDataException("config.yml is not valid YAML.", exception); }
            if (dto == null || dto.SchemaVersion != 1) throw new InvalidDataException("Unsupported theme config schemaVersion.");
            if (!IsValidId(dto.Id)) throw new InvalidDataException("Theme id must contain only lowercase letters, digits, hyphens, and underscores.");
            if (string.IsNullOrWhiteSpace(dto.Name)) throw new InvalidDataException("Theme name is required.");

            var slots = new Dictionary<ThemeSlotKey, string>();
            AddSlot(slots, ThemeSlotKey.ForDayNight(DayPeriod.Day), dto.Slots?.DayNight?.Day);
            AddSlot(slots, ThemeSlotKey.ForDayNight(DayPeriod.Night), dto.Slots?.DayNight?.Night);

            if (dto.Slots?.Weather != null)
            {
                foreach (var conditionEntry in dto.Slots.Weather)
                {
                    if (!Enum.TryParse(conditionEntry.Key, true, out WeatherCondition condition) || condition == WeatherCondition.Unknown)
                        throw new InvalidDataException("Unknown weather condition slot: " + conditionEntry.Key);
                    AddSlot(slots, ThemeSlotKey.ForWeather(condition, DayPeriod.Day), conditionEntry.Value?.Day);
                    AddSlot(slots, ThemeSlotKey.ForWeather(condition, DayPeriod.Night), conditionEntry.Value?.Night);
                }
            }

            if (slots.Count == 0) throw new InvalidDataException("Theme config must declare at least one image slot.");
            var fallbacks = new Dictionary<ThemeSlotKey, ThemeSlotKey[]>();
            if (dto.Fallbacks?.WeatherToDayNight != false)
            {
                foreach (WeatherCondition condition in Enum.GetValues(typeof(WeatherCondition)))
                {
                    if (condition == WeatherCondition.Unknown) continue;
                    foreach (DayPeriod period in Enum.GetValues(typeof(DayPeriod)))
                    {
                        var key = ThemeSlotKey.ForWeather(condition, period);
                        fallbacks[key] = new[] { ThemeSlotKey.ForDayNight(period) };
                    }
                }
            }

            return new ThemeManifest(dto.Id!, dto.Name!, slots, fallbacks);
        }

        public string Serialize(ThemeManifest manifest)
        {
            if (manifest == null) throw new ArgumentNullException(nameof(manifest));
            var dto = new ThemeConfigDto { Id = manifest.Id, Name = manifest.DisplayName };
            foreach (var slot in manifest.Slots)
            {
                if (slot.Key.Kind == ThemeSlotKind.DayNight)
                {
                    if (slot.Key.Period == DayPeriod.Day) dto.Slots.DayNight.Day = slot.Value;
                    else dto.Slots.DayNight.Night = slot.Value;
                }
                else
                {
                    var condition = slot.Key.Condition.ToString().ToLowerInvariant();
                    if (!dto.Slots.Weather.TryGetValue(condition, out var imageSlots))
                    {
                        imageSlots = new DayNightImageDto();
                        dto.Slots.Weather.Add(condition, imageSlots);
                    }
                    if (slot.Key.Period == DayPeriod.Day) imageSlots.Day = slot.Value;
                    else imageSlots.Night = slot.Value;
                }
            }
            dto.Fallbacks.WeatherToDayNight = manifest.Fallbacks.Count > 0;
            return _serializer.Serialize(dto);
        }

        public void ValidateAssets(ThemeManifest manifest, string themeDirectory)
        {
            foreach (var asset in manifest.Slots.Values)
            {
                var fullPath = ResolveAssetPath(themeDirectory, asset);
                if (!File.Exists(fullPath)) throw new InvalidDataException("Theme asset is missing: " + asset);
                ThemeImageValidator.Validate(fullPath);
            }
        }

        public static string ResolveAssetPath(string themeDirectory, string relativePath)
        {
            var safe = NormalizeAssetPath(relativePath);
            var root = Path.GetFullPath(themeDirectory).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            var fullPath = Path.GetFullPath(Path.Combine(root, safe.Replace('/', Path.DirectorySeparatorChar)));
            if (!fullPath.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Theme asset path escaped the theme directory.");
            return fullPath;
        }

        public static string NormalizeAssetPath(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Contains("\\") || value.Contains(":") || Path.IsPathRooted(value))
                throw new InvalidDataException("Theme asset paths must be relative forward-slash paths.");
            var parts = value.Split('/');
            if (parts.Any(part => string.IsNullOrWhiteSpace(part) || part == "." || part == ".."))
                throw new InvalidDataException("Theme asset paths cannot contain empty, dot, or parent segments.");
            var extension = Path.GetExtension(value);
            if (!ZipThemeImporter.AllowedImageExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
                throw new InvalidDataException("Theme assets must use an allowed image extension.");
            return string.Join("/", parts);
        }

        private static void AddSlot(IDictionary<ThemeSlotKey, string> slots, ThemeSlotKey key, string? path)
        {
            if (string.IsNullOrWhiteSpace(path)) return;
            slots[key] = NormalizeAssetPath(path!);
        }

        private static bool IsValidId(string? id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            var validId = id!;
            if (validId.Length > 64 || validId[0] < 'a' || validId[0] > 'z') return false;
            return validId.All(character => (character >= 'a' && character <= 'z') ||
                                       (character >= '0' && character <= '9') || character == '-' || character == '_');
        }

        private sealed class ThemeConfigDto
        {
            public int SchemaVersion { get; set; } = 1;
            public string? Id { get; set; }
            public string? Name { get; set; }
            public ThemeSlotsDto Slots { get; set; } = new ThemeSlotsDto();
            public FallbackConfigDto Fallbacks { get; set; } = new FallbackConfigDto();
        }

        private sealed class ThemeSlotsDto
        {
            public DayNightImageDto DayNight { get; set; } = new DayNightImageDto();
            public Dictionary<string, DayNightImageDto> Weather { get; set; } = new Dictionary<string, DayNightImageDto>(StringComparer.OrdinalIgnoreCase);
        }

        private sealed class DayNightImageDto
        {
            public string? Day { get; set; }
            public string? Night { get; set; }
        }

        private sealed class FallbackConfigDto
        {
            public bool WeatherToDayNight { get; set; } = true;
        }
    }
}
