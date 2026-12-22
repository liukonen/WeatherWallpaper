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
            var locationOffset = TimeSpan.FromSeconds(response.TimezoneOffsetSeconds);
            var observed = response.ObservedUnixSeconds > 0
                ? DateTimeOffset.FromUnixTimeSeconds(response.ObservedUnixSeconds).ToOffset(locationOffset)
                : fallbackTime;
            return new WeatherSnapshot(MapCondition(condition.Id), observed,
                response.Main.TemperatureCelsius, condition.Description);
        }

        public static IEnumerable<WeatherForecast> MapForecast(OpenWeatherForecastWireDto response, DateTimeOffset fallbackTime)
        {
            if (response?.List == null) throw new FormatException("OpenWeather forecast payload is missing the daily list.");
            var items = response.List;
            var locationOffset = TimeSpan.FromSeconds(response.City?.TimezoneOffsetSeconds ?? (int)fallbackTime.Offset.TotalSeconds);
            var result = new List<WeatherForecast>();
            var days = items.GroupBy(item => DateTimeOffset.FromUnixTimeSeconds(item.UnixDt)
                    .ToOffset(locationOffset).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), StringComparer.Ordinal)
                .OrderBy(group => group.Key, StringComparer.Ordinal)
                .Take(3);

            foreach (var day in days)
            {
                var first = day.First();
                var high = day.Max(item => item.Main?.TempMax) ?? 0.0;
                var low = day.Min(item => item.Main?.TempMin) ?? 0.0;
                var condition = MapCondition(first.Weather?[0]?.Id ?? 0);
                var localDay = DateTime.ParseExact(day.Key, "yyyy-MM-dd", CultureInfo.InvariantCulture);
                result.Add(new WeatherForecast(new DateTimeOffset(localDay, locationOffset),
                    condition, high, low, condition.ToString()));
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

    }
}
