using System;

namespace WeatherWallpaper.Contracts.Domain
{
    public enum WeatherCondition
    {
        Unknown,
        Clear,
        PartlyCloudy,
        Cloudy,
        Fog,
        Drizzle,
        Rain,
        Snow,
        Thunderstorm
    }

    public sealed class WeatherSnapshot
    {
        public WeatherSnapshot(WeatherCondition condition, DateTimeOffset observedAt, double? temperatureCelsius = null, string? summary = null)
        {
            Condition = condition;
            ObservedAt = observedAt;
            TemperatureCelsius = temperatureCelsius;
            Summary = summary ?? string.Empty;
        }

        public WeatherCondition Condition { get; }
        public DateTimeOffset ObservedAt { get; }
        public double? TemperatureCelsius { get; }
        public string Summary { get; }
    }
}
