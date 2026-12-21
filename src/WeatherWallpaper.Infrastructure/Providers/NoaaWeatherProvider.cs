using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;
using WeatherWallpaper.Contracts.Abstractions;
using WeatherWallpaper.Contracts.Domain;

namespace WeatherWallpaper.Infrastructure.Providers
{
    public sealed class NoaaWeatherProvider : IWeatherProvider
    {
        public const string ProjectUserAgent = "WeatherWallpaper/1.0 (https://github.com/liukonen/WeatherWallpaper)";
        private readonly IWebClient _web;

        public NoaaWeatherProvider(IWebClient web) => _web = web ?? throw new ArgumentNullException(nameof(web));

        public string Id => "weather-gov";
        public string DisplayName => "National Weather Service";

        public WeatherSnapshot GetCurrent(GeoPoint location, DateTimeOffset now)
        {
            var pointsUrl = new Uri(string.Format(CultureInfo.InvariantCulture,
                "https://api.weather.gov/points/{0:R},{1:R}", location.Latitude, location.Longitude));
            var points = Deserialize<NoaaPointsWireDto>(_web.Get(pointsUrl, ProjectUserAgent));
            var forecast = Deserialize<NoaaForecastWireDto>(_web.Get(NoaaMapper.GetHourlyForecastUri(points), ProjectUserAgent));
            return NoaaMapper.MapHourlyForecast(forecast, now);
        }

        private static T Deserialize<T>(string json)
        {
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
            {
                var serializer = new DataContractJsonSerializer(typeof(T));
                var result = serializer.ReadObject(stream);
                return result is T typed ? typed : throw new FormatException("Weather.gov returned an unexpected JSON document.");
            }
        }

        public IEnumerable<WeatherForecast> GetForecast(GeoPoint location, DateTimeOffset now)
        {
            // NOAA's hourly forecast API returns one record per period; return that as a single-day forecast
            var pointsUrl = new Uri(string.Format(CultureInfo.InvariantCulture,
                "https://api.weather.gov/points/{0:R},{1:R}", location.Latitude, location.Longitude));
            var points = Deserialize<NoaaPointsWireDto>(_web.Get(pointsUrl, ProjectUserAgent));
            var forecast = Deserialize<NoaaForecastWireDto>(_web.Get(NoaaMapper.GetHourlyForecastUri(points), ProjectUserAgent));
            var period = forecast?.Properties?.Periods;
            if (period == null || period.Length == 0) throw new FormatException("Weather.gov returned no forecast periods.");
            var first = period[0];
            var description = first.ShortForecast ?? string.Empty;
            var temperature = first.Temperature;
            if (string.Equals(first.TemperatureUnit, "F", StringComparison.OrdinalIgnoreCase))
                temperature = (temperature - 32.0) * 5.0 / 9.0;
            var observedAt = DateTimeOffset.TryParse(first.StartTime, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal, out var parsed) ? parsed : now;
            yield return new WeatherForecast(
                observedAt.Date,
                WeatherDescriptionMapper.Map(description),
                temperature, temperature, description);
        }
    }
}
