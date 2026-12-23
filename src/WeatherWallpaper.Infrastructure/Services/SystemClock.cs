using System;
using WeatherWallpaper.Contracts.Abstractions;

namespace WeatherWallpaper.Infrastructure.Services
{
    public sealed class SystemClock : IClock
    {
        public static DateTimeOffset Now => DateTimeOffset.Now;
        DateTimeOffset IClock.Now => Now;
    }
}
