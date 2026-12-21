using System;
using System.Runtime.Serialization;


namespace WeatherDesktop.App.Services.External.OpenWeather.Objects
{
    [DataContract]
    internal partial class Sys
    {

        //public int Type { get; set; }

        //public int Id { get; set; }

        //public double Message { get; set; }

        //public string Country { get; set; }

        [DataMember(Name = "sunrise")]
        public Int64 Sunrise { get; set; }

        [DataMember(Name = "sunset")]
        public Int64 Sunset { get; set; }
    }
}
