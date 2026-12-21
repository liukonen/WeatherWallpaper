using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using WeatherWallpaper.Contracts.Domain;

namespace WeatherWallpaper.Infrastructure.Providers
{
    public static class OpenWeatherMapper
    {
        public static WeatherSnapshot Map(OpenWeatherWireDto response, DateTimeOffset fallbackTime)
        {
            if (response?.Main == null || response.Weather == null || response.Weather.Length == 0)
                throw new FormatException("OpenWeather returned an incomplete current-weather payload.");
            var condition = response.Weather[0];
            var observed = response.ObservedUnixSeconds > 0
                ? ToLocalTime(DateTimeOffset.FromUnixTimeSeconds(response.ObservedUnixSeconds))
                : fallbackTime;
            return new WeatherSnapshot(MapCondition(condition.Id), observed,
                response.Main.TemperatureCelsius, condition.Description);
        }

        public static IEnumerable<WeatherForecast> MapForecast(OpenWeatherForecastWireDto response, DateTimeOffset fallbackTime)
        {
            if (response?.List == null) throw new FormatException("OpenWeather forecast payload is missing the daily list.");
            var items = response.List;

            // Group 3-hourly entries by calendar day and compute daily high/low
            var dailyGroups = new Dictionary<string, (double? max, double? min)>();
            foreach (var item in items)
            {
                var utcDate = DateTimeOffset.FromUnixTimeSeconds(item.UnixDt);
                var localDate = utcDate.ToLocalTime();
                var dayKey = localDate.ToString("yyyy-MM-dd");

                double? high = item.Main?.TempMax;
                double? low = item.Main?.TempMin;

                if (!dailyGroups.TryGetValue(dayKey, out var group))
                {
                    dailyGroups[dayKey] = (high, low);
                }
                else
                {
                    if (high.HasValue)
                        group = (group.max.HasValue ? Math.Max(group.max.Value, high.Value) : high.Value, group.min);
                    if (low.HasValue)
                        group = (group.max, group.min.HasValue ? Math.Min(group.min.Value, low.Value) : low.Value);
                    dailyGroups[dayKey] = group;
                }
            }

            var result = new List<WeatherForecast>();
            foreach (var kvp in dailyGroups)
            {
                var dayKey = kvp.Key;
                var (high, low) = kvp.Value;
                var condition = MapCondition(items.First(i =>
                {
                    var utcDate = DateTimeOffset.FromUnixTimeSeconds(i.UnixDt);
                    return utcDate.ToLocalTime().ToString("yyyy-MM-dd") == dayKey;
                }).Weather?[0]?.Id ?? 0);

                result.Add(new WeatherForecast(DateTimeOffset.Parse(dayKey + "T00:00:00Z", CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal),
                    condition, high ?? 0.0, low ?? 0.0, condition.ToString()));
            }
            return result;
        }

        public static WeatherCondition MapCondition(int id)
        {
            if (id >= 200 && id < 300) return WeatherCondition.Thunderstorm;
            if (id >= 300 && id < 400) return WeatherCondition.Drizzle;
            if (id >= 500 && id < 600) return WeatherCondition.Rain;
            if (id >= 600 && id < 700) return WeatherCondition.Snow;
            if (id >= 700 && id < 800) return WeatherCondition.Fog;
            if (id == 800) return WeatherCondition.Clear;
            if (id == 801) return WeatherCondition.PartlyCloudy;
            if (id >= 802 && id <= 804) return WeatherCondition.Cloudy;
            return WeatherCondition.Unknown;
        }

        private static DateTimeOffset ToLocalTime(DateTimeOffset utcTime)
        {
            return utcTime.ToLocalTime();
        }
    }
}