using System.Runtime.Serialization;

namespace WeatherWallpaper.Infrastructure.Providers
{
    [DataContract]
    public sealed class OpenMeteoWireDto
    {
        [DataMember(Name = "utc_offset_seconds")]
        public int UtcOffsetSeconds { get; set; }

        [DataMember(Name = "current")]
        public OpenMeteoCurrentWireDto? Current { get; set; }

        [DataMember(Name = "daily")]
        public OpenMeteoDailyWireDto? Daily { get; set; }
    }

    [DataContract]
    public sealed class OpenMeteoCurrentWireDto
    {
        [DataMember(Name = "time")]
        public string? Time { get; set; }

        [DataMember(Name = "temperature_2m")]
        public double TemperatureCelsius { get; set; }

        [DataMember(Name = "weather_code")]
        public int WeatherCode { get; set; }
    }

    [DataContract]
    public sealed class OpenMeteoDailyWireDto
    {
        [DataMember(Name = "time")]
        public string[]? Time { get; set; }

        [DataMember(Name = "temperature_2m_max")]
        public double[]? Temperature2mMax { get; set; }

        [DataMember(Name = "temperature_2m_min")]
        public double[]? Temperature2mMin { get; set; }

        [DataMember(Name = "weather_code")]
        public int[]? Weathercode { get; set; }
    }
}
