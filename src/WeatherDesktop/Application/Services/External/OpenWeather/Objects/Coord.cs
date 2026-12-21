

using System.Runtime.Serialization;

namespace WeatherDesktop.App.Services.External.OpenWeather.Objects
{
    [DataContract]
    internal partial class Coord
    {

        [DataMember(Name = "lon")]
        public double Lon { get; set; }

        [DataMember(Name = "lat")]
        public double Lat { get; set; }
    }
}
