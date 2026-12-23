using System;

namespace WeatherWallpaper.Contracts.Domain
{
    public sealed class WeatherForecast
    {
        public WeatherForecast(DateTimeOffset date, WeatherCondition condition, double highCelsius, double lowCelsius, string summary)
        {
            Date = date;
            Condition = condition;
            HighCelsius = highCelsius;
            LowCelsius = lowCelsius;
            Summary = summary;
        }

        public DateTimeOffset Date { get; }
        public WeatherCondition Condition { get; }
        public double HighCelsius { get; }
        public double LowCelsius { get; }
        public string Summary { get; }

        public double HighFahrenheit => HighCelsius * 9.0 / 5.0 + 32;
        public double LowFahrenheit => LowCelsius * 9.0 / 5.0 + 32;
    }
}