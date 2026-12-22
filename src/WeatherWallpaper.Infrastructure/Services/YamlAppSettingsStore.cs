using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using YamlDotNet.Serialization;
using WeatherWallpaper.Contracts.Abstractions;
using WeatherWallpaper.Contracts.Domain;

namespace WeatherWallpaper.Infrastructure.Services
{
    public sealed class YamlAppSettingsStore : IAppSettings
    {
        private readonly string _path;
        private readonly DpapiProtector _protector;
        private readonly bool _importLegacy;
        private readonly string _legacySettingsPath;
        private readonly object _sync = new object();
        private Dictionary<string, string>? _values;

        public YamlAppSettingsStore(string? path = null, DpapiProtector? protector = null, bool importLegacy = true,
            string? legacySettingsPath = null)
        {
            _path = path ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "WeatherWallpaper", "settings.yaml");
            _protector = protector ?? new DpapiProtector();
            _importLegacy = importLegacy;
            _legacySettingsPath = legacySettingsPath ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "WeatherDesktop", "settings.yaml");
        }

        public string? Get(string key)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            lock (_sync)
            {
                EnsureLoaded();
                if (!_values!.TryGetValue(key, out var value)) return null;
                return IsSecret(key) ? TryUnprotect(value, key) : value;
            }
        }

        public void Set(string key, string value)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            if (value == null) throw new ArgumentNullException(nameof(value));
            lock (_sync)
            {
                EnsureLoaded();
                _values![key] = IsSecret(key) ? _protector.Protect(value, key) : value;
                Persist();
            }
        }

        public GeoPoint? GetLocation()
        {
            var latitude = Get("Location.Latitude");
            var longitude = Get("Location.Longitude");
            if (!TryCoordinate(latitude, out var lat) || !TryCoordinate(longitude, out var lon))
            {
                // Older WeatherDesktop versions stored encrypted coordinates as "lat,lon".
                var legacy = Get("LatLong")?.Split(',');
                if (legacy == null || legacy.Length != 2 || !TryCoordinate(legacy[0], out lat) || !TryCoordinate(legacy[1], out lon))
                    return null;
            }

            try { return new GeoPoint(lat, lon); }
            catch (ArgumentOutOfRangeException) { return null; }
        }

        public void SetLocation(GeoPoint location)
        {
            Set("Location.Latitude", location.Latitude.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
            Set("Location.Longitude", location.Longitude.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
        }

        public WallpaperMode GetWallpaperMode() =>
            Enum.TryParse(Get("Wallpaper.Mode"), true, out WallpaperMode mode) ? mode : WallpaperMode.WeatherAndDayNight;

        public void SetWallpaperMode(WallpaperMode mode) => Set("Wallpaper.Mode", mode.ToString());

        private void EnsureLoaded()
        {
            if (_values != null) return;
            if (File.Exists(_path))
            {
                try
                {
                    _values = new DeserializerBuilder().Build().Deserialize<Dictionary<string, string>>(File.ReadAllText(_path))
                        ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                }
                catch (YamlDotNet.Core.YamlException exception)
                {
                    throw new InvalidDataException("The settings YAML is invalid.", exception);
                }
                return;
            }

            _values = _importLegacy ? ImportLegacySettings() : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (!_values.ContainsKey("Wallpaper.Mode")) _values["Wallpaper.Mode"] = WallpaperMode.DayNightOnly.ToString();
            if (_values.Count > 0) Persist();
        }

        private Dictionary<string, string> ImportLegacySettings()
        {
            var imported = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (File.Exists(_legacySettingsPath))
            {
                var legacy = new DeserializerBuilder().Build().Deserialize<Dictionary<string, string>>(File.ReadAllText(_legacySettingsPath));
                if (legacy != null)
                    foreach (var item in legacy) imported[item.Key] = item.Value;
            }

            try
            {
                foreach (var key in ConfigurationManager.AppSettings.AllKeys)
                    if (key != null && !imported.ContainsKey(key)) imported[key] = ConfigurationManager.AppSettings[key] ?? string.Empty;
            }
            catch (ConfigurationErrorsException)
            {
                // A damaged legacy config must not prevent a fresh settings store.
            }
            return imported;
        }

        private string TryUnprotect(string value, string key)
        {
            try { return _protector.Unprotect(value, key); }
            catch (CryptographicException) { return string.Empty; }
            catch (FormatException) { return string.Empty; }
        }

        private void Persist()
        {
            var directory = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            var yaml = new SerializerBuilder().Build().Serialize(_values);
            var temporary = _path + ".tmp";
            try
            {
                File.WriteAllText(temporary, yaml, new UTF8Encoding(false));
                if (File.Exists(_path)) File.Replace(temporary, _path, null);
                else File.Move(temporary, _path);
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }

        private static bool IsSecret(string key) =>
            key.EndsWith(".apikey", StringComparison.OrdinalIgnoreCase) ||
            key.EndsWith(".api_key", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(key, "LatLong", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(key, "zipcode", StringComparison.OrdinalIgnoreCase);

        private static bool TryCoordinate(string? text, out double value) =>
            double.TryParse(text, System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out value);
    }
}
