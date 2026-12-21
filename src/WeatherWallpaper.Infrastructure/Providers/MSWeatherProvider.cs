using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Xml;
using WeatherWallpaper.Contracts.Abstractions;
using WeatherWallpaper.Contracts.Domain;

namespace WeatherWallpaper.Infrastructure.Providers
{
    /// <summary>
    /// MSN Weather (MSWeather) provider.
    /// Uses the MSN Weather API with a ZIP code lookup.
    /// Requires MSWeather.ZipCode setting to be configured for current weather.
    /// </summary>
    public sealed class MSWeatherProvider : IWeatherProvider
    {
        private readonly IWebClient _web;
        private readonly IAppSettings _settings;

        private const string c_ApiBaseUrl = "https://weather.service.msn.com/data.aspx";

        private static readonly Dictionary<int, WeatherCondition> SkyCodeMap = new Dictionary<int, WeatherCondition>
        {
            // Thunderstorm codes
            { 0, WeatherCondition.Thunderstorm },
            { 1, WeatherCondition.Thunderstorm },
            { 2, WeatherCondition.Thunderstorm },
            { 3, WeatherCondition.Thunderstorm },
            { 4, WeatherCondition.Thunderstorm },
            { 17, WeatherCondition.Thunderstorm },
            { 35, WeatherCondition.Thunderstorm },
            // Rain codes
            { 5, WeatherCondition.Rain },
            { 6, WeatherCondition.Rain },
            { 7, WeatherCondition.Rain },
            { 8, WeatherCondition.Rain },
            { 9, WeatherCondition.Rain },
            { 10, WeatherCondition.Rain },
            { 11, WeatherCondition.Rain },
            { 12, WeatherCondition.Rain },
            // Snow codes
            { 13, WeatherCondition.Snow },
            { 14, WeatherCondition.Snow },
            { 15, WeatherCondition.Snow },
            { 16, WeatherCondition.Snow },
            { 41, WeatherCondition.Snow },
            { 42, WeatherCondition.Snow },
            { 43, WeatherCondition.Snow },
            { 46, WeatherCondition.Snow },
            // Rain codes (showers)
            { 18, WeatherCondition.Rain },
            { 40, WeatherCondition.Rain },
            { 45, WeatherCondition.Rain },
            // Thunderstorm codes
            { 37, WeatherCondition.Thunderstorm },
            { 38, WeatherCondition.Thunderstorm },
            { 47, WeatherCondition.Thunderstorm },
            // Partly cloudy codes
            { 34, WeatherCondition.PartlyCloudy },
            // Unknown / unmapped codes
            { 19, WeatherCondition.Unknown },
            { 44, WeatherCondition.Unknown },
            // Cloudy codes
            { 20, WeatherCondition.Cloudy },
            { 21, WeatherCondition.Cloudy },
            { 22, WeatherCondition.Cloudy },
            { 23, WeatherCondition.Cloudy },
            { 24, WeatherCondition.Cloudy },
            { 25, WeatherCondition.Cloudy },
            { 26, WeatherCondition.Cloudy },
            { 27, WeatherCondition.Cloudy },
            { 28, WeatherCondition.Cloudy },
            { 29, WeatherCondition.Cloudy },
            { 30, WeatherCondition.Cloudy },
            { 31, WeatherCondition.Cloudy },
            { 32, WeatherCondition.Cloudy },
            // Fog/Haze codes
            { 39, WeatherCondition.Fog },
            // Partly cloudy codes
            { 33, WeatherCondition.PartlyCloudy },
            // Clear codes
            { 36, WeatherCondition.Clear }
        };

        public MSWeatherProvider(IWebClient web, IAppSettings settings)
        {
            _web = web ?? throw new ArgumentNullException(nameof(web));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public string Id => "msweather";
        public string DisplayName => "MSN Weather (MSWeather)";

        public WeatherSnapshot GetCurrent(GeoPoint location, DateTimeOffset now)
        {
            string locationQuery = GetLocationQuery(location);

            var uri = new Uri(string.Format(
                CultureInfo.InvariantCulture,
                "{0}?weasearchstr={1}&culture=en-US&weadegreetype=F&src=outlook",
                c_ApiBaseUrl, Uri.EscapeDataString(locationQuery)));

            try
            {
                var xml = _web.Get(uri, "WeatherWallpaper/1.0 (MSWeather)");
                var snapshot = ParseMsnWeatherXml(xml, now);

                if (snapshot != null && !string.IsNullOrWhiteSpace(snapshot.Summary))
                {
                    return snapshot;
                }

                return new WeatherSnapshot(
                    WeatherCondition.Unknown,
                    now,
                    null,
                    $"MSN Weather: location data unavailable for '{locationQuery}'. Check MSWeather.ZipCode setting."
                );
            }
            catch (Exception ex)
            {
                return new WeatherSnapshot(
                    WeatherCondition.Unknown,
                    now,
                    null,
                    $"MSN Weather error: {ex.Message}. Ensure MSWeather.ZipCode is set to a valid 5-digit ZIP."
                );
            }
        }

        public IEnumerable<WeatherForecast> GetForecast(GeoPoint location, DateTimeOffset now)
        {
            // MSN Weather forecast endpoint not yet adapted for this library version.
            // Return empty forecast and instruct user to use Open-Meteo or OpenWeather.
            return Enumerable.Empty<WeatherForecast>();
        }

        private string GetLocationQuery(GeoPoint location)
        {
            string zip = _settings.Get("MSWeather.ZipCode");
            if (!string.IsNullOrWhiteSpace(zip) && zip.Length == 5 && int.TryParse(zip, out _))
            {
                return zip;
            }

            return $"{location.Latitude:F4},{location.Longitude:F4}";
        }

        private WeatherSnapshot ParseMsnWeatherXml(string xml, DateTimeOffset now)
        {
            try
            {
                var doc = new XmlDocument();
                doc.LoadXml(xml);

                var currentNode = doc.SelectSingleNode("//current");
                if (currentNode == null) return null;

                int temperature = 0;
                if (currentNode.Attributes["temperature"] != null &&
                    int.TryParse(currentNode.Attributes["temperature"].Value, out int tempVal))
                    temperature = tempVal;

                int skyCode = 0;
                if (currentNode.Attributes["skycode"] != null &&
                    int.TryParse(currentNode.Attributes["skycode"].Value, out int skyVal))
                    skyCode = skyVal;

                string skyText = currentNode.Attributes["skytext"] != null
                    ? currentNode.Attributes["skytext"].Value
                    : "";

                var condition = MapSkyCodeToCondition(skyCode);
                var summary = $"{skyText}, {temperature}°F";

                return new WeatherSnapshot(
                    condition,
                    now,
                    temperature,
                    summary
                );
            }
            catch
            {
                return null;
            }
        }

        private static WeatherCondition MapSkyCodeToCondition(int skyCode)
        {
            if (SkyCodeMap.TryGetValue(skyCode, out var condition))
                return condition;
            return WeatherCondition.Unknown;
        }
    }
}