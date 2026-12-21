using System;
using System.Collections.Generic;
using System.Globalization;

namespace WeatherDesktop.Infrastructure.Services
{
    /// <summary>Gets approximate coordinates based on the public IP address.</summary>
    public static class IpLocationLookup
    {
        private static readonly Uri Endpoint = new Uri("https://ipapi.co/json/", UriKind.Absolute);
        private const string UserAgent = "WeatherDesktop/1.0";
        private const int RequestTimeoutMilliseconds = 10000;

        public static bool TryGetCurrentCoordinates(out double latitude, out double longitude)
        {
            string city;
            return TryGetCurrentLocation(out latitude, out longitude, out city);
        }

        public static bool TryGetCurrentLocation(out double latitude, out double longitude, out string city)
        {
            var json = WebHandler.CallSite(Endpoint, UserAgent, RequestTimeoutMilliseconds);
            return TryParseLocation(json, out latitude, out longitude, out city);
        }

        internal static bool TryParseCoordinates(string json, out double latitude, out double longitude)
        {
            string city;
            return TryParseLocation(json, out latitude, out longitude, out city);
        }

        internal static bool TryParseLocation(string json, out double latitude, out double longitude, out string city)
        {
            latitude = 0;
            longitude = 0;
            city = null;
            if (string.IsNullOrWhiteSpace(json)) return false;

            IDictionary<string, object> response;
            try
            {
                response = JsonHandler.DeserializeObject(json);
            }
            catch (System.Runtime.Serialization.SerializationException)
            {
                return false;
            }
            catch (ArgumentException)
            {
                return false;
            }
            catch (InvalidOperationException)
            {
                return false;
            }

            object error;
            if (response.TryGetValue("error", out error) && error != null)
            {
                bool isError;
                if (error is bool) isError = (bool)error;
                else if (!bool.TryParse(Convert.ToString(error, CultureInfo.InvariantCulture), out isError)) isError = true;
                if (isError) return false;
            }

            object rawLatitude;
            object rawLongitude;
            if (!response.TryGetValue("latitude", out rawLatitude) ||
                !response.TryGetValue("longitude", out rawLongitude) ||
                rawLatitude == null || rawLongitude == null)
                return false;

            object rawCity;
            if (response.TryGetValue("city", out rawCity) && rawCity != null)
                city = Convert.ToString(rawCity, CultureInfo.InvariantCulture)?.Trim();

            try
            {
                latitude = Convert.ToDouble(rawLatitude, CultureInfo.InvariantCulture);
                longitude = Convert.ToDouble(rawLongitude, CultureInfo.InvariantCulture);
            }
            catch (Exception exception) when (exception is FormatException || exception is InvalidCastException || exception is OverflowException)
            {
                return false;
            }

            return !double.IsNaN(latitude) && !double.IsInfinity(latitude) && latitude >= -90 && latitude <= 90 &&
                   !double.IsNaN(longitude) && !double.IsInfinity(longitude) && longitude >= -180 && longitude <= 180;
        }
    }
}
