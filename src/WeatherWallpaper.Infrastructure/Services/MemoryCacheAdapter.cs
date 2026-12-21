using System;
using System.Runtime.Caching;
using WeatherWallpaper.Contracts.Abstractions;

namespace WeatherWallpaper.Infrastructure.Services
{
    public sealed class MemoryCacheAdapter : IMemoryCache
    {
        private readonly MemoryCache _cache;

        public MemoryCacheAdapter() => _cache = MemoryCache.Default;

        public bool TryGet<T>(string key, out T? value)
        {
            var item = _cache.Get(key);
            if (item is T typed)
            {
                value = typed;
                return true;
            }
            value = default;
            return false;
        }

        public void Set<T>(string key, T value, TimeSpan lifetime) =>
            _cache.Set(key, value!, DateTimeOffset.UtcNow.Add(lifetime));

        public void Remove(string key) => _cache.Remove(key);
    }
}
