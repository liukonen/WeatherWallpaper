using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;
using WeatherWallpaper.Contracts.Abstractions;
using WeatherWallpaper.Contracts.Domain;
using WeatherWallpaper.Infrastructure.Services;

namespace WeatherWallpaper.Infrastructure.Providers
{
    public sealed class NoaaWeatherProvider : IWeatherProvider, IWeatherProviderCacheLifetime
    {
        public const string ProjectUserAgent = "WeatherWallpaper/1.0 (https://github.com/liukonen/WeatherWallpaper)";
        private static readonly TimeSpan DefaultCacheLifetime = TimeSpan.FromMinutes(30);
        private static readonly TimeSpan MaximumCacheLifetime = TimeSpan.FromHours(1);
        private readonly IWebClient _web;

        public NoaaWeatherProvider(IWebClient web) => _web = web ?? throw new ArgumentNullException(nameof(web));

        public string Id => "weather-gov";
        public string DisplayName => "National Weather Service";
        public TimeSpan? LastCacheLifetime { get; private set; }

        public WeatherSnapshot GetCurrent(GeoPoint location, DateTimeOffset now)
        {
            var pointsUrl = new Uri(string.Format(CultureInfo.InvariantCulture,
                "https://api.weather.gov/points/{0:R},{1:R}", location.Latitude, location.Longitude));
            var pointsResponse = GetResponse(pointsUrl);
            var points = Deserialize<NoaaPointsWireDto>(pointsResponse.Content);
            var forecastResponse = GetResponse(NoaaMapper.GetHourlyForecastUri(points));
            UpdateCacheLifetime(pointsResponse, forecastResponse);
            var forecast = Deserialize<NoaaForecastWireDto>(forecastResponse.Content);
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
            var pointsResponse = GetResponse(pointsUrl);
            var points = Deserialize<NoaaPointsWireDto>(pointsResponse.Content);
            var forecastUrl = NoaaMapper.GetForecastUri(points?.Properties?.Forecast);
            var forecastResponse = GetResponse(forecastUrl);
            UpdateCacheLifetime(pointsResponse, forecastResponse);
            var forecast = Deserialize<NoaaForecastWireDto>(forecastResponse.Content);
            return NoaaMapper.MapDailyForecast(forecast);
        }

        private HttpResponseData GetResponse(Uri uri)
        {
            if (_web is IHttpResponseMetadataClient metadataClient)
                return metadataClient.GetWithMetadata(uri, ProjectUserAgent);
            return new HttpResponseData(_web.Get(uri, ProjectUserAgent), null);
        }

        private void UpdateCacheLifetime(HttpResponseData pointsResponse, HttpResponseData forecastResponse)
        {
            var pointsLifetime = EffectiveCacheLifetime(pointsResponse.CacheLifetime);
            var forecastLifetime = EffectiveCacheLifetime(forecastResponse.CacheLifetime);
            LastCacheLifetime = pointsLifetime < forecastLifetime ? pointsLifetime : forecastLifetime;
        }

        private static TimeSpan EffectiveCacheLifetime(TimeSpan? cacheLifetime)
        {
            if (!cacheLifetime.HasValue) return DefaultCacheLifetime;
            if (cacheLifetime.Value <= TimeSpan.Zero) return TimeSpan.Zero;
            return cacheLifetime.Value > MaximumCacheLifetime ? MaximumCacheLifetime : cacheLifetime.Value;
        }
    }
}
