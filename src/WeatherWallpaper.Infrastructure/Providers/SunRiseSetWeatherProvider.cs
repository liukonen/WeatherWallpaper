using System;
using System.Globalization;
using System.Net;
using System.Web.Script.Serialization;
using WeatherWallpaper.Contracts.Abstractions;
using WeatherWallpaper.Contracts.Domain;

namespace WeatherWallpaper.Infrastructure.Providers
{
    public sealed class SunRiseSetWeatherProvider : ISunWindowProvider
    {
        private readonly IWebClient _web;
        private readonly JavaScriptSerializer _json = new JavaScriptSerializer();

        public SunRiseSetWeatherProvider(IWebClient web) => _web = web ?? throw new ArgumentNullException(nameof(web));
        public string Id => "sunrise-sunset-api";

        public SunWindow GetSunWindow(GeoPoint location, DateTimeOffset date)
        {
            var uri = new Uri(string.Format(CultureInfo.InvariantCulture,
                "https://api.sunrise-sunset.org/json?lat={0:R}&lng={1:R}&date={2:yyyy-MM-dd}&formatted=0",
                location.Latitude, location.Longitude, date));
            var response = _json.DeserializeObject(_web.Get(uri, "WeatherWallpaper/1.0 (https://github.com/liukonen/WeatherWallpaper)"))
                as System.Collections.Generic.IDictionary<string, object>;
            if (response == null || !response.TryGetValue("results", out var rawResults) ||
                rawResults is not System.Collections.Generic.IDictionary<string, object> results ||
                !results.TryGetValue("sunrise", out var sunriseValue) || !results.TryGetValue("sunset", out var sunsetValue))
                throw new FormatException("The sunrise/sunset API returned an unexpected payload.");

            var sunrise = DateTimeOffset.Parse(Convert.ToString(sunriseValue, CultureInfo.InvariantCulture)!, CultureInfo.InvariantCulture);
            var sunset = DateTimeOffset.Parse(Convert.ToString(sunsetValue, CultureInfo.InvariantCulture)!, CultureInfo.InvariantCulture);
            return new SunWindow(sunrise, sunset);
        }
    }
}
