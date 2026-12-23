using System;
using System.Globalization;
using System.IO;
using System.Net;
using WeatherWallpaper.Contracts.Abstractions;

namespace WeatherWallpaper.Infrastructure.Services
{
    public sealed class HttpWebClient : IHttpResponseMetadataClient
    {
        private readonly int _timeoutMilliseconds;

        public HttpWebClient(int timeoutMilliseconds = 15000)
        {
            if (timeoutMilliseconds <= 0) throw new ArgumentOutOfRangeException(nameof(timeoutMilliseconds));
            _timeoutMilliseconds = timeoutMilliseconds;
        }

        public string Get(Uri uri, string userAgent)
            => GetWithMetadata(uri, userAgent).Content;

        public HttpResponseData GetWithMetadata(Uri uri, string userAgent)
        {
            if (uri == null) throw new ArgumentNullException(nameof(uri));
            if (uri.Scheme != Uri.UriSchemeHttps) throw new InvalidOperationException("Provider requests must use HTTPS.");

            var request = (HttpWebRequest)WebRequest.Create(uri);
            request.Method = "GET";
            request.UserAgent = string.IsNullOrWhiteSpace(userAgent) ? "WeatherWallpaper/1.0" : userAgent;
            request.Timeout = _timeoutMilliseconds;
            request.ReadWriteTimeout = _timeoutMilliseconds;
            // .NET Framework's Deflate decoder can reject the zlib-wrapped deflate
            // payload returned by Open-Meteo. Request gzip only; the API supports it.
            request.AutomaticDecompression = DecompressionMethods.GZip;
            using (var response = (HttpWebResponse)request.GetResponse())
            using (var stream = response.GetResponseStream())
            using (var reader = new StreamReader(stream))
                return new HttpResponseData(reader.ReadToEnd(), GetCacheLifetime(response));
        }

        private static TimeSpan? GetCacheLifetime(HttpWebResponse response)
        {
            var cacheControl = response.Headers["Cache-Control"];
            if (HasNoCacheDirective(cacheControl)) return TimeSpan.Zero;
            var maxAgeSeconds = GetMaxAgeSeconds(cacheControl);
            if (maxAgeSeconds.HasValue)
                return GetMaxAgeLifetime(response, maxAgeSeconds.Value);

            return GetExpiresLifetime(response.Headers["Expires"]);
        }

        private static bool HasNoCacheDirective(string? cacheControl)
        {
            if (cacheControl == null || string.IsNullOrWhiteSpace(cacheControl)) return false;
            foreach (var rawDirective in cacheControl.Split(','))
            {
                var directive = rawDirective.Trim();
                var separator = directive.IndexOf('=');
                var name = separator < 0 ? directive : directive.Substring(0, separator).Trim();
                if (string.Equals(name, "no-cache", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(name, "no-store", StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private static long? GetMaxAgeSeconds(string? cacheControl)
        {
            if (cacheControl == null || string.IsNullOrWhiteSpace(cacheControl)) return null;
            long? maxAgeSeconds = null;
            foreach (var rawDirective in cacheControl.Split(','))
            {
                var directive = rawDirective.Trim();
                var separator = directive.IndexOf('=');
                if (separator < 0 || !string.Equals(directive.Substring(0, separator).Trim(), "max-age",
                        StringComparison.OrdinalIgnoreCase))
                    continue;

                var value = directive.Substring(separator + 1).Trim().Trim('"');
                if (long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed))
                    maxAgeSeconds = parsed;
            }
            return maxAgeSeconds;
        }

        private static TimeSpan GetMaxAgeLifetime(HttpWebResponse response, long maxAgeSeconds)
        {
            var ageSeconds = ParseSeconds(response.Headers["Age"]);
            if (DateTimeOffset.TryParse(response.Headers["Date"], CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var responseDate))
            {
                var apparentAge = (DateTimeOffset.UtcNow - responseDate).TotalSeconds;
                if (apparentAge > ageSeconds) ageSeconds = (long)Math.Floor(apparentAge);
            }

            return BoundedCacheLifetime(maxAgeSeconds - ageSeconds);
        }

        private static TimeSpan? GetExpiresLifetime(string? expiresHeader)
        {
            if (DateTimeOffset.TryParse(expiresHeader, CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var expires))
                return BoundedCacheLifetime((long)Math.Floor((expires - DateTimeOffset.UtcNow).TotalSeconds));

            return null;
        }

        private static long ParseSeconds(string? value) =>
            long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds) && seconds > 0
                ? seconds
                : 0;

        private static TimeSpan BoundedCacheLifetime(long seconds)
        {
            if (seconds <= 0) return TimeSpan.Zero;
            return TimeSpan.FromSeconds(Math.Min(seconds, (long)TimeSpan.FromHours(1).TotalSeconds));
        }
    }
}
