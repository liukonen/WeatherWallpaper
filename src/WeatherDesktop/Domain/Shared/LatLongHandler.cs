

namespace WeatherDesktop.Domain.Shared
{
    using System;
    using System.Globalization;
using WeatherDesktop.Infrastructure.Services;

    public static class LatLongHandler
    {
        public static double Lat
        {
            get
            {
                double latitude;
                double longitude;
                return TryGetCoordinates(out latitude, out longitude) ? latitude : 0;
            }
        }
        public static double Lng
        {
            get
            {
                double latitude;
                double longitude;
                return TryGetCoordinates(out latitude, out longitude) ? longitude : 0;
            }
        }

        public static bool HasRecord()
        {
            double latitude;
            double longitude;
            return TryGetCoordinates(out latitude, out longitude);
        }

        public static void Set(double dLat, double dLng)
        {
            if (double.IsNaN(dLat) || double.IsInfinity(dLat) || dLat < -90 || dLat > 90)
                throw new ArgumentOutOfRangeException(nameof(dLat), "Latitude must be between -90 and 90 degrees.");
            if (double.IsNaN(dLng) || double.IsInfinity(dLng) || dLng < -180 || dLng > 180)
                throw new ArgumentOutOfRangeException(nameof(dLng), "Longitude must be between -180 and 180 degrees.");

            EncryptedAppSettingsHandler.LatLong = string.Join(",",
                dLat.ToString("R", CultureInfo.InvariantCulture),
                dLng.ToString("R", CultureInfo.InvariantCulture));
        }

        private static bool TryGetCoordinates(out double latitude, out double longitude)
        {
            latitude = 0;
            longitude = 0;
            var value = EncryptedAppSettingsHandler.LatLong;
            if (string.IsNullOrWhiteSpace(value)) return false;

            var parts = value.Split(',');
            return parts.Length == 2 &&
                double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out latitude) &&
                double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out longitude) &&
                !double.IsNaN(latitude) && !double.IsInfinity(latitude) && latitude >= -90 && latitude <= 90 &&
                !double.IsNaN(longitude) && !double.IsInfinity(longitude) && longitude >= -180 && longitude <= 180;
        }
    }
}
