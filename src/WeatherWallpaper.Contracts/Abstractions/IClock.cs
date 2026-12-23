using System;

namespace WeatherWallpaper.Contracts.Abstractions
{
    public interface IClock
    {
        DateTimeOffset Now { get; }
    }
}
