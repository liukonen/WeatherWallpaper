using System;
using System.Globalization;
using WeatherWallpaper.Contracts.Domain;

namespace WeatherWallpaper.Infrastructure.Providers
{
    public static class NoaaMapper
    {
        public static Uri GetHourlyForecastUri(NoaaPointsWireDto points)
        {
            var value = points?.Properties?.ForecastHourly;
            if (string.IsNullOrWhiteSpace(value) || !Uri.TryCreate(value, UriKind.Absolute, out var uri) ||
                uri.Scheme != Uri.UriSchemeHttps || !string.Equals(uri.Host, "api.weather.gov", StringComparison.OrdinalIgnoreCase))
                throw new FormatException("Weather.gov did not return a valid hourly forecast URL.");
            return uri;
        }

        public static WeatherSnapshot MapHourlyForecast(NoaaForecastWireDto forecast, DateTimeOffset fallbackTime)
        {
            var period = forecast?.Properties?.Periods;
            if (period == null || period.Length == 0) throw new FormatException("Weather.gov returned no forecast periods.");
            var first = period[0];
            var description = first.ShortForecast ?? string.Empty;
            var temperature = first.Temperature;
            if (string.Equals(first.TemperatureUnit, "F", StringComparison.OrdinalIgnoreCase))
                temperature = (temperature - 32.0) * 5.0 / 9.0;
            var observedAt = DateTimeOffset.TryParse(first.StartTime, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal, out var parsed) ? parsed : fallbackTime;
            return new WeatherSnapshot(WeatherDescriptionMapper.Map(description), observedAt, temperature, description);
        }
    }
}
