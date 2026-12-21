using System;
using System.Collections.Generic;
using WeatherWallpaper.Contracts.Domain;

namespace WeatherWallpaper.Contracts.Abstractions
{
    public interface IWeatherProvider
    {
        string Id { get; }
        string DisplayName { get; }
        WeatherSnapshot GetCurrent(GeoPoint location, DateTimeOffset now);

        /// <summary>
        /// Returns a 3-day daily forecast (starting today + 2 more days).
        /// Implementations may throw NotSupportedException if the provider does not support forecasts.
        /// </summary>
        IEnumerable<WeatherForecast> GetForecast(GeoPoint location, DateTimeOffset now);
    }
}
