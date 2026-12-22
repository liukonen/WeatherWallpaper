using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using WeatherWallpaper.Contracts.Domain;

namespace WeatherWallpaper.Infrastructure.Providers
{
    public static class NoaaMapper
    {
        public static Uri GetHourlyForecastUri(NoaaPointsWireDto points)
        {
            return GetForecastUri(points?.Properties?.ForecastHourly);
        }

        public static Uri GetForecastUri(string? forecastUrl)
        {
            var value = forecastUrl;
            if (string.IsNullOrWhiteSpace(value) || !Uri.TryCreate(value, UriKind.Absolute, out var uri) ||
                uri.Scheme != Uri.UriSchemeHttps || !string.Equals(uri.Host, "api.weather.gov", StringComparison.OrdinalIgnoreCase))
                throw new FormatException("Weather.gov did not return a valid forecast URL.");
            return uri;
        }

        public static WeatherSnapshot MapHourlyForecast(NoaaForecastWireDto forecast, DateTimeOffset fallbackTime)
        {
            var period = forecast?.Properties?.Periods;
            if (period == null || period.Length == 0) throw new FormatException("Weather.gov returned no forecast periods.");
            var current = period.FirstOrDefault(candidate =>
                DateTimeOffset.TryParse(candidate.StartTime, CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var start) &&
                DateTimeOffset.TryParse(candidate.EndTime, CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var end) &&
                start <= fallbackTime && fallbackTime < end);
            if (current == null)
            {
                current = period.FirstOrDefault(candidate =>
                    DateTimeOffset.TryParse(candidate.StartTime, CultureInfo.InvariantCulture,
                        DateTimeStyles.None, out var start) && start >= fallbackTime) ?? period[0];
            }

            var description = current.ShortForecast ?? string.Empty;
            var temperature = current.Temperature;
            if (string.Equals(current.TemperatureUnit, "F", StringComparison.OrdinalIgnoreCase))
                temperature = (temperature - 32.0) * 5.0 / 9.0;
            // NOAA's current value is derived from a forecast period, not an observation timestamp.
            // Anchor the cache age to the time this forecast was fetched, not its future start time.
            return new WeatherSnapshot(WeatherDescriptionMapper.Map(description), fallbackTime, temperature, description);
        }

        public static IReadOnlyList<WeatherForecast> MapDailyForecast(NoaaForecastWireDto forecast)
        {
            var periods = forecast?.Properties?.Periods;
            if (periods == null || periods.Length == 0)
                throw new FormatException("Weather.gov returned no forecast periods.");

            var groups = new SortedDictionary<DateTime, List<NoaaForecastPeriodWireDto>>();
            foreach (var period in periods)
            {
                if (!DateTimeOffset.TryParse(period.StartTime, CultureInfo.InvariantCulture,
                        DateTimeStyles.None, out var start))
                    continue;

                var localDate = start.Date;
                if (!groups.TryGetValue(localDate, out var dayPeriods))
                {
                    dayPeriods = new List<NoaaForecastPeriodWireDto>();
                    groups.Add(localDate, dayPeriods);
                }
                dayPeriods.Add(period);
            }

            var result = new List<WeatherForecast>();
            foreach (var group in groups)
            {
                if (result.Count == 3) break;

                var day = group.Value;
                var daytime = day.Where(period => period.IsDaytime).ToArray();
                var nighttime = day.Where(period => !period.IsDaytime).ToArray();
                var highPeriods = daytime.Length > 0 ? daytime : day.ToArray();
                var lowPeriods = nighttime.Length > 0 ? nighttime : day.ToArray();
                var highSource = highPeriods.OrderByDescending(period => ToCelsius(period)).First();
                var lowSource = lowPeriods.OrderBy(period => ToCelsius(period)).First();
                var conditionSource = daytime.FirstOrDefault() ?? day[0];
                var parsedStart = DateTimeOffset.Parse(conditionSource.StartTime!, CultureInfo.InvariantCulture,
                    DateTimeStyles.None);
                var summary = conditionSource.ShortForecast ?? string.Empty;

                result.Add(new WeatherForecast(
                    new DateTimeOffset(group.Key, parsedStart.Offset),
                    WeatherDescriptionMapper.Map(summary),
                    ToCelsius(highSource),
                    ToCelsius(lowSource),
                    summary));
            }

            if (result.Count == 0)
                throw new FormatException("Weather.gov returned no parseable forecast periods.");
            return result;
        }

        private static double ToCelsius(NoaaForecastPeriodWireDto period) =>
            string.Equals(period.TemperatureUnit, "F", StringComparison.OrdinalIgnoreCase)
                ? (period.Temperature - 32.0) * 5.0 / 9.0
                : period.Temperature;
    }
}
