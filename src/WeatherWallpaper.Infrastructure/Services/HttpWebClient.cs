using System;
using System.IO;
using System.Net;
using WeatherWallpaper.Contracts.Abstractions;

namespace WeatherWallpaper.Infrastructure.Services
{
    public sealed class HttpWebClient : IWebClient
    {
        private readonly int _timeoutMilliseconds;

        public HttpWebClient(int timeoutMilliseconds = 15000)
        {
            if (timeoutMilliseconds <= 0) throw new ArgumentOutOfRangeException(nameof(timeoutMilliseconds));
            _timeoutMilliseconds = timeoutMilliseconds;
        }

        public string Get(Uri uri, string userAgent)
        {
            if (uri == null) throw new ArgumentNullException(nameof(uri));
            if (uri.Scheme != Uri.UriSchemeHttps) throw new InvalidOperationException("Provider requests must use HTTPS.");

            var request = (HttpWebRequest)WebRequest.Create(uri);
            request.Method = "GET";
            request.UserAgent = string.IsNullOrWhiteSpace(userAgent) ? "WeatherWallpaper/1.0" : userAgent;
            request.Timeout = _timeoutMilliseconds;
            request.ReadWriteTimeout = _timeoutMilliseconds;
            request.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            using (var response = (HttpWebResponse)request.GetResponse())
            using (var stream = response.GetResponseStream())
            using (var reader = new StreamReader(stream))
                return reader.ReadToEnd();
        }
    }
}
