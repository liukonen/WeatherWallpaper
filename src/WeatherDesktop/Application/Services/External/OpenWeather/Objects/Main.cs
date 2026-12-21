
using System.Runtime.Serialization;

namespace WeatherDesktop.App.Services.External.OpenWeather.Objects
{
    [DataContract]
    internal partial class Main
    {

        [DataMember(Name = "temp")]
        public double Temp { get; set; }

        [DataMember(Name = "humidity")]
        public int Humidity { get; set; }

        //public double Pressure { get; set; }

        [DataMember(Name = "temp_min")]
        public double Temp_min { get; set; }

        [DataMember(Name = "temp_max")]
        public double Temp_max { get; set; }
    }
}
