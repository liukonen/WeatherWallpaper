using System;
using WeatherWallpaper.Contracts.Abstractions;
using WeatherWallpaper.Contracts.Domain;

namespace WeatherWallpaper.Core.Services
{
    /// <summary>NOAA-style sunrise/sunset approximation without a network dependency.</summary>
    public sealed class SolarCalculator : ISunWindowProvider
    {
        public string Id => "solar-calculation";

        public SunWindow GetSunWindow(GeoPoint location, DateTimeOffset date)
        {
            // Use the location's mean-solar offset, not the PC's time zone. This keeps
            // day/night decisions tied to the coordinates even for remote locations.
            var locationOffset = TimeSpan.FromMinutes(Math.Round(location.Longitude * 4.0, MidpointRounding.AwayFromZero));
            var locationDate = date.ToOffset(locationOffset);
            var day = locationDate.DayOfYear;
            var longitudeHour = location.Longitude / 15.0;
            var sunrise = CalculateUtcHour(day, location.Latitude, longitudeHour, true, out var state);
            var localDate = new DateTimeOffset(locationDate.Date, locationOffset);

            if (state < 0) return new SunWindow(localDate.AddDays(1), localDate.AddDays(2));
            if (state > 0) return new SunWindow(localDate, localDate.AddDays(1));

            var sunset = CalculateUtcHour(day, location.Latitude, longitudeHour, false, out _);
            var sunriseLocal = localDate.AddHours(NormalizeHour(sunrise + locationOffset.TotalHours));
            var sunsetLocal = localDate.AddHours(NormalizeHour(sunset + locationOffset.TotalHours));
            if (sunsetLocal <= sunriseLocal) sunsetLocal = sunsetLocal.AddDays(1);
            return new SunWindow(sunriseLocal, sunsetLocal);
        }

        private static double CalculateUtcHour(int day, double latitude, double longitudeHour, bool isSunrise, out int state)
        {
            var approximate = day + (((isSunrise ? 6 : 18) - longitudeHour) / 24.0);
            var meanAnomaly = 0.9856 * approximate - 3.289;
            var trueLongitude = NormalizeDegrees(meanAnomaly + 1.916 * Sin(meanAnomaly) + 0.020 * Sin(2 * meanAnomaly) + 282.634);
            var rightAscension = NormalizeDegrees(Atan(0.91764 * Tan(trueLongitude)));
            rightAscension += Math.Floor(trueLongitude / 90.0) * 90.0 - Math.Floor(rightAscension / 90.0) * 90.0;
            rightAscension /= 15.0;
            var sinDeclination = 0.39782 * Sin(trueLongitude);
            var cosDeclination = Math.Cos(Math.Asin(sinDeclination));
            var cosHourAngle = (Math.Cos(ToRadians(90.833)) - sinDeclination * Math.Sin(ToRadians(latitude))) /
                               (cosDeclination * Math.Cos(ToRadians(latitude)));
            if (cosHourAngle > 1) { state = -1; return 0; }
            if (cosHourAngle < -1) { state = 1; return 0; }

            state = 0;
            var hourAngle = Math.Acos(cosHourAngle) * 180.0 / Math.PI;
            if (isSunrise) hourAngle = 360.0 - hourAngle;
            hourAngle /= 15.0;
            var localMeanTime = hourAngle + rightAscension - 0.06571 * approximate - 6.622;
            return NormalizeHour(localMeanTime - longitudeHour);
        }

        private static double NormalizeDegrees(double value) => (value % 360.0 + 360.0) % 360.0;
        private static double NormalizeHour(double value) => (value % 24.0 + 24.0) % 24.0;
        private static double ToRadians(double degrees) => degrees * Math.PI / 180.0;
        private static double Sin(double degrees) => Math.Sin(ToRadians(degrees));
        private static double Tan(double degrees) => Math.Tan(ToRadians(degrees));
        private static double Atan(double value) => Math.Atan(value) * 180.0 / Math.PI;
    }
}
