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
            long? maxAgeSeconds = null;
            if (!string.IsNullOrWhiteSpace(cacheControl))
            {
                foreach (var rawDirective in cacheControl.Split(','))
                {
                    var directive = rawDirective.Trim();
                    var separator = directive.IndexOf('=');
                    var name = separator < 0 ? directive : directive.Substring(0, separator).Trim();
                    if (string.Equals(name, "no-cache", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(name, "no-store", StringComparison.OrdinalIgnoreCase))
                        return TimeSpan.Zero;

                    if (string.Equals(name, "max-age", StringComparison.OrdinalIgnoreCase) && separator >= 0)
                    {
                        var value = directive.Substring(separator + 1).Trim().Trim('"');
                        if (long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed))
                            maxAgeSeconds = parsed;
                    }
                }
            }

            if (maxAgeSeconds.HasValue)
            {
                var ageSeconds = ParseSeconds(response.Headers["Age"]);
                var dateHeader = response.Headers["Date"];
                if (DateTimeOffset.TryParse(dateHeader, CultureInfo.InvariantCulture,
                        DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var responseDate))
                {
                    var apparentAge = (DateTimeOffset.UtcNow - responseDate).TotalSeconds;
                    if (apparentAge > ageSeconds) ageSeconds = (long)Math.Floor(apparentAge);
                }

                return BoundedCacheLifetime(maxAgeSeconds.Value - ageSeconds);
            }

            var expiresHeader = response.Headers["Expires"];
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
