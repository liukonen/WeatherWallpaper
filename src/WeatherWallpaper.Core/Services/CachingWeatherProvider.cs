using System;
using System.Collections.Generic;
using System.Linq;
using WeatherWallpaper.Contracts.Abstractions;
using WeatherWallpaper.Contracts.Domain;

namespace WeatherWallpaper.Core.Services
{
    public sealed class CachingWeatherProvider : IWeatherProvider, IWeatherProviderCacheControl
    {
        private readonly IWeatherProvider _inner;
        private readonly IMemoryCache _cache;
        private readonly TimeSpan _lifetime;

        public CachingWeatherProvider(IWeatherProvider inner, IMemoryCache cache, TimeSpan? lifetime = null)
        {
            _inner = inner ?? throw new ArgumentNullException(nameof(inner));
            _cache = cache ?? throw new ArgumentNullException(nameof(cache));
            _lifetime = lifetime ?? TimeSpan.FromMinutes(30);
        }

        public string Id => _inner.Id;
        public string DisplayName => _inner.DisplayName;

        public WeatherSnapshot GetCurrent(GeoPoint location, DateTimeOffset now)
        {
            var key = CurrentCacheKey(location);
            if (_cache.TryGet<WeatherSnapshot>(key, out var snapshot) && snapshot != null)
                return snapshot;

            snapshot = _inner.GetCurrent(location, now);
            var lifetime = GetCacheLifetime();
            if (lifetime > TimeSpan.Zero) _cache.Set(key, snapshot, lifetime);
            return snapshot;
        }

        public IEnumerable<WeatherForecast> GetForecast(GeoPoint location, DateTimeOffset now)
        {
            var key = ForecastCacheKey(location);
            if (_cache.TryGet<IReadOnlyList<WeatherForecast>>(key, out var forecasts) && forecasts != null)
                return forecasts;

            IReadOnlyList<WeatherForecast> fetched = _inner.GetForecast(location, now).ToList().AsReadOnly();
            var lifetime = GetCacheLifetime();
            if (lifetime > TimeSpan.Zero) _cache.Set<IReadOnlyList<WeatherForecast>>(key, fetched, lifetime);
            return fetched;
        }

        public void Invalidate(GeoPoint location)
        {
            _cache.Remove(CurrentCacheKey(location));
            _cache.Remove(ForecastCacheKey(location));
        }

        private string CurrentCacheKey(GeoPoint location) => string.Concat(Id, ":current:", location);

        private string ForecastCacheKey(GeoPoint location) => string.Concat(Id, ":forecast:", location);

        private TimeSpan GetCacheLifetime() =>
            _inner is IWeatherProviderCacheLifetime cacheLifetime && cacheLifetime.LastCacheLifetime.HasValue
                ? cacheLifetime.LastCacheLifetime.Value
                : _lifetime;
    }
}
