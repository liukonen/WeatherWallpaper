using System;
using System.Collections.Generic;
using WeatherWallpaper.Contracts.Domain;

namespace WeatherWallpaper.Infrastructure.Providers
{
    public static class OpenMeteoMapper
    {
        public static WeatherSnapshot Map(OpenMeteoWireDto response, DateTimeOffset fallbackTime)
        {
            if (response?.Current == null) throw new FormatException("Open-Meteo did not return current conditions.");
            var current = response.Current;
            var observedAt = ParseProviderTime(current.Time, response.UtcOffsetSeconds, fallbackTime);
            return new WeatherSnapshot(MapCondition(current.WeatherCode), observedAt, current.TemperatureCelsius,
                Description(current.WeatherCode));
        }

        public static WeatherCondition MapCondition(int code)
        {
            switch (code)
            {
                case 0:
                case 1: return WeatherCondition.Clear;
                case 2: return WeatherCondition.PartlyCloudy;
                case 3: return WeatherCondition.Cloudy;
                case 45:
                case 48: return WeatherCondition.Fog;
                case >= 51 and <= 57: return WeatherCondition.Drizzle;
                case >= 61 and <= 67:
                case >= 80 and <= 82: return WeatherCondition.Rain;
                case >= 71 and <= 77:
                case >= 85 and <= 86: return WeatherCondition.Snow;
                case >= 95 and <= 99: return WeatherCondition.Thunderstorm;
                default: return WeatherCondition.Unknown;
            }
        }

        private static string Description(int code)
        {
            switch (code)
            {
                case 0: return "Clear sky";
                case 1: return "Mainly clear";
                case 2: return "Partly cloudy";
                case 3: return "Overcast";
                case 45: case 48: return "Fog";
                case 51: case 53: case 55: case 56: case 57: return "Drizzle";
                case 61: case 63: case 65: case 66: case 67: case 80: case 81: case 82: return "Rain";
                case 71: case 73: case 75: case 77: case 85: case 86: return "Snow";
                case 95: case 96: case 97: case 99: return "Thunderstorm";
                default: return "Unknown weather";
            }
        }

        public static IEnumerable<WeatherForecast> MapForecast(OpenMeteoWireDto response, DateTimeOffset fallbackTime)
        {
            if (response?.Daily == null) throw new FormatException("Open-Meteo did not return daily forecast data.");
            var daily = response.Daily;
            if (daily.Time == null || daily.Temperature2mMax == null || daily.Temperature2mMin == null ||
                daily.Weathercode == null)
                throw new FormatException("Open-Meteo daily forecast is missing required arrays.");

            var count = Math.Min(3, Math.Min(daily.Time.Length,
                Math.Min(daily.Temperature2mMax.Length, Math.Min(daily.Temperature2mMin.Length, daily.Weathercode.Length))));

            for (var i = 0; i < count; i++)
            {
                var localDate = ParseProviderDate(daily.Time[i], response.UtcOffsetSeconds, fallbackTime.AddDays(i));
                yield return new WeatherForecast(
                    localDate,
                    MapCondition(daily.Weathercode[i]),
                    daily.Temperature2mMax[i],
                    daily.Temperature2mMin[i],
                    Description(daily.Weathercode[i]));
            }
        }

        private static DateTimeOffset ParseProviderTime(string? value, int offsetSeconds, DateTimeOffset fallback)
        {
            if (value == null || string.IsNullOrWhiteSpace(value)) return fallback;
            if (DateTimeOffset.TryParse(value, System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out var withOffset) &&
                (value.EndsWith("Z", StringComparison.OrdinalIgnoreCase) || HasExplicitOffset(value)))
                return withOffset;

            if (DateTime.TryParse(value, System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out var localTime))
                return new DateTimeOffset(DateTime.SpecifyKind(localTime, DateTimeKind.Unspecified),
                    TimeSpan.FromSeconds(offsetSeconds));

            return fallback;
        }

        private static DateTimeOffset ParseProviderDate(string? value, int offsetSeconds, DateTimeOffset fallback)
        {
            if (DateTime.TryParseExact(value, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out var localDate))
                return new DateTimeOffset(DateTime.SpecifyKind(localDate.Date, DateTimeKind.Unspecified),
                    TimeSpan.FromSeconds(offsetSeconds));

            return new DateTimeOffset(DateTime.SpecifyKind(fallback.Date, DateTimeKind.Unspecified), fallback.Offset);
        }

        private static bool HasExplicitOffset(string value)
        {
            var timeSeparator = value.IndexOf('T');
            if (timeSeparator < 0) timeSeparator = value.IndexOf(' ');
            return timeSeparator >= 0 &&
                (value.IndexOf('+', timeSeparator) >= 0 || value.IndexOf('-', timeSeparator) >= 0);
        }
    }
}
