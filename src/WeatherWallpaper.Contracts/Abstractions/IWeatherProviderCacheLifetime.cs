using System;

namespace WeatherWallpaper.Contracts.Abstractions
{
    /// <summary>Exposes the freshness lifetime of the most recently fetched provider data.</summary>
    public interface IWeatherProviderCacheLifetime
    {
        TimeSpan? LastCacheLifetime { get; }
    }
}
