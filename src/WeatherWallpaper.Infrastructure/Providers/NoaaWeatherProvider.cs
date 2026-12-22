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
            var forecastUrl = NoaaMapper.GetForecastUri(points?.Properties?.Forecast);
            var forecast = Deserialize<NoaaForecastWireDto>(_web.Get(forecastUrl, ProjectUserAgent));
            return NoaaMapper.MapDailyForecast(forecast);
        }
    }
}
