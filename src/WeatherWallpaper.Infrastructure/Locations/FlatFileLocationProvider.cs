using System;
using System.Globalization;
using System.IO;
using WeatherWallpaper.Contracts.Abstractions;
using WeatherWallpaper.Contracts.Domain;

namespace WeatherWallpaper.Infrastructure.Locations
{
    public sealed class FlatFileLocationProvider : ILocationProvider
    {
        private readonly IAppSettings _settings;
        private readonly string _csvPath;

        public FlatFileLocationProvider(IAppSettings settings, string csvPath)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _csvPath = csvPath ?? throw new ArgumentNullException(nameof(csvPath));
        }

        public string Id => "us-zip";

        public GeoPoint? TryGetLocation()
        {
            var zip = _settings.Get("Location.ZipCode") ?? _settings.Get("zipcode");
            if (zip == null || string.IsNullOrWhiteSpace(zip) || zip.Length != 5 || !AllDigits(zip) || !File.Exists(_csvPath)) return null;

            foreach (var line in File.ReadLines(_csvPath))
            {
                var fields = line.Split(';');
                if (fields.Length < 5 || !string.Equals(fields[0], zip, StringComparison.Ordinal)) continue;
                if (double.TryParse(fields[3], NumberStyles.Float, CultureInfo.InvariantCulture, out var latitude) &&
                    double.TryParse(fields[4], NumberStyles.Float, CultureInfo.InvariantCulture, out var longitude))
                    return new GeoPoint(latitude, longitude);
            }
            return null;
        }

        private static bool AllDigits(string value)
        {
            foreach (var character in value)
                if (character < '0' || character > '9') return false;
            return true;
        }
    }
}
