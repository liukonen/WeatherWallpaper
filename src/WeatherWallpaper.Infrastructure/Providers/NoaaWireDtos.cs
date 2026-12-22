using System.Runtime.Serialization;

namespace WeatherWallpaper.Infrastructure.Providers
{
    [DataContract]
    public sealed class NoaaPointsWireDto
    {
        [DataMember(Name = "properties")]
        public NoaaPointsPropertiesWireDto? Properties { get; set; }
    }

    [DataContract]
    public sealed class NoaaPointsPropertiesWireDto
    {
        [DataMember(Name = "forecast")]
        public string? Forecast { get; set; }

        [DataMember(Name = "forecastHourly")]
        public string? ForecastHourly { get; set; }
    }

    [DataContract]
    public sealed class NoaaForecastWireDto
    {
        [DataMember(Name = "properties")]
        public NoaaForecastPropertiesWireDto? Properties { get; set; }
    }

    [DataContract]
    public sealed class NoaaForecastPropertiesWireDto
    {
        [DataMember(Name = "periods")]
        public NoaaForecastPeriodWireDto[]? Periods { get; set; }
    }

    [DataContract]
    public sealed class NoaaForecastPeriodWireDto
    {
        [DataMember(Name = "startTime")]
        public string? StartTime { get; set; }

        [DataMember(Name = "endTime")]
        public string? EndTime { get; set; }

        [DataMember(Name = "temperature")]
        public double Temperature { get; set; }

        [DataMember(Name = "temperatureUnit")]
        public string? TemperatureUnit { get; set; }

        [DataMember(Name = "shortForecast")]
        public string? ShortForecast { get; set; }

        [DataMember(Name = "isDaytime")]
        public bool IsDaytime { get; set; }
    }
}
