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
    public sealed class OpenWeatherProvider : IWeatherProvider
    {
        private readonly IWebClient _web;
        private readonly IAppSettings _settings;

        public OpenWeatherProvider(IWebClient web, IAppSettings settings)
        {
            _web = web ?? throw new ArgumentNullException(nameof(web));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public string Id => "open-weather";
        public string DisplayName => "OpenWeather";

        public WeatherSnapshot GetCurrent(GeoPoint location, DateTimeOffset now)
        {
            var apiKey = _settings.Get("OpenWeather.ApiKey") ?? _settings.Get("OpenWeatherMap.APIKey");
            if (string.IsNullOrWhiteSpace(apiKey)) throw new InvalidOperationException("OpenWeather requires an API key.");
            var uri = new Uri(string.Format(CultureInfo.InvariantCulture,
                "https://api.openweathermap.org/data/2.5/weather?lat={0:R}&lon={1:R}&appid={2}&units=metric",
                location.Latitude, location.Longitude, Uri.EscapeDataString(apiKey)));
            var json = _web.Get(uri, "WeatherWallpaper/1.0 (https://github.com/liukonen/WeatherWallpaper)");
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
            {
                var serializer = new DataContractJsonSerializer(typeof(OpenWeatherWireDto));
                return OpenWeatherMapper.Map((OpenWeatherWireDto)serializer.ReadObject(stream)!, now);
            }
        }

        public IEnumerable<WeatherForecast> GetForecast(GeoPoint location, DateTimeOffset now)
        {
            var apiKey = _settings.Get("OpenWeather.ApiKey") ?? _settings.Get("OpenWeatherMap.APIKey");
            if (string.IsNullOrWhiteSpace(apiKey)) throw new InvalidOperationException("OpenWeather requires an API key.");
            var uri = new Uri(string.Format(CultureInfo.InvariantCulture,
                "https://api.openweathermap.org/data/2.5/forecast?lat={0:R}&lon={1:R}&appid={2}&units=metric",
                location.Latitude, location.Longitude, Uri.EscapeDataString(apiKey)));
            var json = _web.Get(uri, "WeatherWallpaper/1.0 (https://github.com/liukonen/WeatherWallpaper)");
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
            {
                var serializer = new DataContractJsonSerializer(typeof(OpenWeatherForecastWireDto));
                var response = (OpenWeatherForecastWireDto)serializer.ReadObject(stream);
                return OpenWeatherMapper.MapForecast(response, now);
            }
        }
    }
}
