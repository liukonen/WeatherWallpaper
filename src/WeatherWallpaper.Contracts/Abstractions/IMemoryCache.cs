using System;

namespace WeatherWallpaper.Contracts.Abstractions
{
    public interface IMemoryCache
    {
        bool TryGet<T>(string key, out T? value);
        void Set<T>(string key, T value, TimeSpan lifetime);
        void Remove(string key);
    }
}
