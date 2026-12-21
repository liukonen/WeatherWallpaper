using System;
using System.Globalization;
using WeatherDesktop.Infrastructure.Resources;

namespace WeatherDesktop.Infrastructure.Services
{
    /// <summary>
    /// Estimates a nearby US city from the bundled ZIP-code centroids. This does not
    /// send a device's precise coordinates to a third-party reverse-geocoding service.
    /// </summary>
    internal static class LocationCityLookup
    {
        private const double MaximumDistanceKilometers = 100;

        internal static string FindNearestCity(double latitude, double longitude)
        {
            return FindNearestCity(latitude, longitude, ZipCodeItemsResources.ZipCodeItems);
        }

        internal static string FindNearestCity(double latitude, double longitude, string zipCodeData)
        {
            if (string.IsNullOrWhiteSpace(zipCodeData)) return null;

            var nearestCity = (string)null;
            var nearestDistance = double.MaxValue;

            foreach (var line in zipCodeData.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var fields = line.Split(';');
                if (fields.Length < 5 || fields[0].Length != 5 ||
                    !double.TryParse(fields[3], NumberStyles.Float, CultureInfo.InvariantCulture, out var cityLatitude) ||
                    !double.TryParse(fields[4], NumberStyles.Float, CultureInfo.InvariantCulture, out var cityLongitude))
                    continue;

                var distance = DistanceKilometers(latitude, longitude, cityLatitude, cityLongitude);
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearestCity = string.IsNullOrWhiteSpace(fields[2])
                        ? fields[1].Trim()
                        : fields[1].Trim() + ", " + fields[2].Trim();
                }
            }

            return nearestDistance <= MaximumDistanceKilometers ? nearestCity : null;
        }

        private static double DistanceKilometers(double latitude1, double longitude1, double latitude2, double longitude2)
        {
            const double earthRadiusKilometers = 6371.0;
            var latitudeDelta = ToRadians(latitude2 - latitude1);
            var longitudeDelta = ToRadians(longitude2 - longitude1);
            var a = Math.Sin(latitudeDelta / 2) * Math.Sin(latitudeDelta / 2) +
                    Math.Cos(ToRadians(latitude1)) * Math.Cos(ToRadians(latitude2)) *
                    Math.Sin(longitudeDelta / 2) * Math.Sin(longitudeDelta / 2);
            a = Math.Max(0, Math.Min(1, a));
            return earthRadiusKilometers * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        }

        private static double ToRadians(double degrees)
        {
            return degrees * Math.PI / 180.0;
        }
    }
}
