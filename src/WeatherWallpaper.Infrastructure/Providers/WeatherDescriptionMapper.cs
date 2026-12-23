using System;
using WeatherWallpaper.Contracts.Domain;

namespace WeatherWallpaper.Infrastructure.Providers
{
    public static class WeatherDescriptionMapper
    {
        public static WeatherCondition Map(string? description)
        {
            var text = (description ?? string.Empty).ToLowerInvariant();
            if (text.Contains("thunder")) return WeatherCondition.Thunderstorm;
            if (text.Contains("snow") || text.Contains("sleet")) return WeatherCondition.Snow;
            if (text.Contains("drizzle")) return WeatherCondition.Drizzle;
            if (text.Contains("rain") || text.Contains("shower")) return WeatherCondition.Rain;
            if (text.Contains("fog") || text.Contains("mist")) return WeatherCondition.Fog;
            if (text.Contains("overcast") || text.StartsWith("cloudy", StringComparison.Ordinal))
                return WeatherCondition.Cloudy;
            if (text.Contains("cloud")) return WeatherCondition.PartlyCloudy;
            if (text.Contains("clear") || text.Contains("sun")) return WeatherCondition.Clear;
            return WeatherCondition.Unknown;
        }
    }
}
