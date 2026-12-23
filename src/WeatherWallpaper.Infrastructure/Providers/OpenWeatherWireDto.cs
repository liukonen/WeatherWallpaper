using System.Runtime.Serialization;

namespace WeatherWallpaper.Infrastructure.Providers
{
    [DataContract]
    public sealed class OpenWeatherWireDto
    {
        [DataMember(Name = "weather")]
        public OpenWeatherConditionWireDto[]? Weather { get; set; }

        [DataMember(Name = "main")]
        public OpenWeatherMainWireDto? Main { get; set; }

        [DataMember(Name = "dt")]
        public long ObservedUnixSeconds { get; set; }

        [DataMember(Name = "timezone")]
        public int TimezoneOffsetSeconds { get; set; }
    }

    [DataContract]
    public sealed class OpenWeatherConditionWireDto
    {
        [DataMember(Name = "id")]
        public int Id { get; set; }

        [DataMember(Name = "description")]
        public string? Description { get; set; }
    }

    [DataContract]
    public sealed class OpenWeatherMainWireDto
    {
        [DataMember(Name = "temp")]
        public double TemperatureCelsius { get; set; }
    }

    [DataContract]
    public sealed class OpenWeatherForecastWireDto
    {
        [DataMember(Name = "city")]
        public OpenWeatherCityWireDto? City { get; set; }

        [DataMember(Name = "list")]
        public OpenWeatherForecastItemWireDto[]? List { get; set; }
    }

    [DataContract]
    public sealed class OpenWeatherCityWireDto
    {
        [DataMember(Name = "timezone")]
        public int TimezoneOffsetSeconds { get; set; }
    }

    [DataContract]
    public sealed class OpenWeatherForecastItemWireDto
    {
        [DataMember(Name = "dt")]
        public long UnixDt { get; set; }

        [DataMember(Name = "main")]
        public OpenWeatherForecastMainWireDto? Main { get; set; }

        [DataMember(Name = "weather")]
        public OpenWeatherConditionWireDto[]? Weather { get; set; }
    }

    [DataContract]
    public sealed class OpenWeatherForecastMainWireDto
    {
        [DataMember(Name = "temp_min")]
        public double TempMin { get; set; }

        [DataMember(Name = "temp_max")]
        public double TempMax { get; set; }
    }
}
