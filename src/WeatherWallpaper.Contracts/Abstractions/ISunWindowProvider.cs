using System;
using WeatherWallpaper.Contracts.Domain;

namespace WeatherWallpaper.Contracts.Abstractions
{
    public interface ISunWindowProvider
    {
        string Id { get; }
        SunWindow GetSunWindow(GeoPoint location, DateTimeOffset date);
    }
}
