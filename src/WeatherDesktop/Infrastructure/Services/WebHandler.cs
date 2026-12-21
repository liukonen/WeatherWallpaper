using System.IO;
using System.Net;
using System;


namespace WeatherDesktop.Infrastructure.Services
{
    public class WebHandler
    {
        private static readonly WebHandler instance = new WebHandler();
        private readonly int _defaultTimeoutMilliseconds = 15000;
        private WebHandler() { }

        public static WebHandler Instance
        {
            get { return instance; }
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Performance", "CA1822:MarkMembersAsStatic")]
        public string CallSite(string Url) => CallSite(new Uri(Url, UriKind.Absolute), string.Empty, _defaultTimeoutMilliseconds);

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Performance", "CA1822:MarkMembersAsStatic")]
        public string CallSite(string Url, string UserAgent)
        {
            return CallSite(new Uri(Url, UriKind.Absolute), UserAgent, _defaultTimeoutMilliseconds);
        }

        public static string CallSite(Uri Url) => CallSite(Url, string.Empty);

        public static string CallSite(Uri Url, string UserAgent)
        {
            return CallSite(Url, UserAgent, 15000);
        }

        public static string CallSite(Uri Url, string UserAgent, int timeoutMilliseconds)
        {
            if (Url == null) throw new ArgumentNullException(nameof(Url));
            if (timeoutMilliseconds <= 0) throw new ArgumentOutOfRangeException(nameof(timeoutMilliseconds));

            var request = (HttpWebRequest)WebRequest.Create(Url);
            if (!string.IsNullOrWhiteSpace(UserAgent)) { request.UserAgent = UserAgent; }
            request.Headers.Add("Accept-Encoding", "gzip,deflate");
            request.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            request.AllowAutoRedirect = true;
            request.Timeout = timeoutMilliseconds;
            request.ReadWriteTimeout = timeoutMilliseconds;

            using (WebResponse response = request.GetResponse())
            using (var reader = new StreamReader(response.GetResponseStream()))
                return reader.ReadToEnd();
        }
    }
}

