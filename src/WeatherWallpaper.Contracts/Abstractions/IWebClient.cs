using System;

namespace WeatherWallpaper.Contracts.Abstractions
{
    public interface IWebClient
    {
        string Get(Uri uri, string userAgent);
    }
}
