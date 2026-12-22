using System;
using WeatherWallpaper.Contracts.Abstractions;

namespace WeatherWallpaper.Infrastructure.Services
{
    public interface IHttpResponseMetadataClient : IWebClient
    {
        HttpResponseData GetWithMetadata(Uri uri, string userAgent);
    }

    public sealed class HttpResponseData
    {
        public HttpResponseData(string content, TimeSpan? cacheLifetime)
        {
            Content = content ?? throw new ArgumentNullException(nameof(content));
            CacheLifetime = cacheLifetime;
        }

        public string Content { get; }
        public TimeSpan? CacheLifetime { get; }
    }
}
