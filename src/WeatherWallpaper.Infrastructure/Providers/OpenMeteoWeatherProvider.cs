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
    public sealed class OpenMeteoWeatherProvider : IWeatherProvider
    {
        private readonly IWebClient _web;
        private readonly string _userAgent;

        public OpenMeteoWeatherProvider(IWebClient web, string userAgent = "WeatherWallpaper/1.0 (https://github.com/liukonen/WeatherWallpaper)")
        {
            _web = web ?? throw new ArgumentNullException(nameof(web));
            _userAgent = userAgent;
        }

        public string Id => "open-meteo";
        public string DisplayName => "Open-Meteo";

        public WeatherSnapshot GetCurrent(GeoPoint location, DateTimeOffset now)
        {
            var uri = new Uri(string.Format(CultureInfo.InvariantCulture,
                "https://api.open-meteo.com/v1/forecast?latitude={0:R}&longitude={1:R}&current=temperature_2m,weather_code&timezone=auto",
                location.Latitude, location.Longitude));
            var json = _web.Get(uri, _userAgent);
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
            {
                var serializer = new DataContractJsonSerializer(typeof(OpenMeteoWireDto));
                var response = (OpenMeteoWireDto?)serializer.ReadObject(stream)
                    ?? throw new FormatException("Open-Meteo did not return a valid current-conditions payload.");
                return OpenMeteoMapper.Map(response, now);
            }
        }

        public IEnumerable<WeatherForecast> GetForecast(GeoPoint location, DateTimeOffset now)
        {
            var uri = new Uri(string.Format(CultureInfo.InvariantCulture,
                "https://api.open-meteo.com/v1/forecast?latitude={0:R}&longitude={1:R}&daily=temperature_2m_max,temperature_2m_min,weather_code&timezone=auto&forecast_days=3",
                location.Latitude, location.Longitude));
            var json = _web.Get(uri, _userAgent);
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
            {
                var serializer = new DataContractJsonSerializer(typeof(OpenMeteoWireDto));
                var response = (OpenMeteoWireDto?)serializer.ReadObject(stream)
                    ?? throw new FormatException("Open-Meteo did not return a valid forecast payload.");
                return OpenMeteoMapper.MapForecast(response, now);
            }
        }
    }
}
