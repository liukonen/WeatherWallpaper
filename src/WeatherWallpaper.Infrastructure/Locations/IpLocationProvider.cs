using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Runtime.Serialization;
using System.Web.Script.Serialization;
using WeatherWallpaper.Contracts.Abstractions;
using WeatherWallpaper.Contracts.Domain;

namespace WeatherWallpaper.Infrastructure.Locations
{
    public sealed class IpLocationProvider : ILocationProvider
    {
        private readonly IWebClient _web;
        private readonly JavaScriptSerializer _json = new JavaScriptSerializer();
        private readonly IAppSettings _settings;

        public IpLocationProvider(IWebClient web, IAppSettings settings)
        {
            _web = web ?? throw new ArgumentNullException(nameof(web));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }
        public string Id => "ip";

        public GeoPoint? TryGetLocation()
        {
            try
            {
                var response = _json.DeserializeObject(_web.Get(new Uri("https://ipwho.is/json/"),
                    "WeatherWallpaper/1.0 (https://github.com/liukonen/WeatherWallpaper)")) as IDictionary<string, object>;
                if (response == null || IsApiError(response) || !response.TryGetValue("latitude", out var lat) ||
                    !response.TryGetValue("longitude", out var lon) || !response.TryGetValue("city", out var city))
                    return null;
                var geo = new GeoPoint(Convert.ToDouble(lat, CultureInfo.InvariantCulture),
                    Convert.ToDouble(lon, CultureInfo.InvariantCulture));
                if (city != null && city.ToString() != string.Empty)
                    _settings.Set("Location.IpCity", city.ToString());
                return geo;
            }
            catch (Exception exception) when (exception is FormatException || exception is InvalidCastException || exception is OverflowException || exception is ArgumentOutOfRangeException)
            {
                return null;
            }
            catch (WebException) { return null; }
            catch (IOException) { return null; }
            catch (SerializationException) { return null; }
            catch (InvalidOperationException) { return null; }
            catch (ArgumentException) { return null; }
        }

        private static bool IsApiError(IDictionary<string, object> response)
        {
            if (!response.TryGetValue("error", out var error) || error == null)
                return false;

            // Boolean true means error
            if (error is bool boolean)
                return boolean;

            // Numeric zero means no error
            if (error is int intVal && intVal == 0)
                return false;
            if (error is double doubleVal && doubleVal == 0.0)
                return false;

            // Any other type (string, non-zero number, etc.) indicates an error
            return true;
        }
    }
}
