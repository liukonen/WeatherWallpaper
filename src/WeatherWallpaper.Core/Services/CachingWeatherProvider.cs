using System;
using System.Collections.Generic;
using WeatherWallpaper.Contracts.Abstractions;
using WeatherWallpaper.Contracts.Domain;

namespace WeatherWallpaper.Core.Services
{
    public sealed class CachingWeatherProvider : IWeatherProvider
    {
        private readonly IWeatherProvider _inner;
        private readonly IMemoryCache _cache;
        private readonly TimeSpan _lifetime;

        public CachingWeatherProvider(IWeatherProvider inner, IMemoryCache cache, TimeSpan? lifetime = null)
        {
            _inner = inner ?? throw new ArgumentNullException(nameof(inner));
            _cache = cache ?? throw new ArgumentNullException(nameof(cache));
            _lifetime = lifetime ?? TimeSpan.FromMinutes(10);
        }

        public string Id => _inner.Id;
        public string DisplayName => _inner.DisplayName;

        public WeatherSnapshot GetCurrent(GeoPoint location, DateTimeOffset now)
        {
            var key = string.Concat(Id, ":", location.ToString());
            if (_cache.TryGet<WeatherSnapshot>(key, out var snapshot) && snapshot != null &&
                now - snapshot.ObservedAt < _lifetime)
                return snapshot;

            snapshot = _inner.GetCurrent(location, now);
            _cache.Set(key, snapshot, _lifetime);
            return snapshot;
        }

        public IEnumerable<WeatherForecast> GetForecast(GeoPoint location, DateTimeOffset now) =>
            _inner.GetForecast(location, now);
    }
}
