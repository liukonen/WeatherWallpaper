

using System.Runtime.Serialization;

namespace WeatherDesktop.App.Services.External.OpenWeather.Objects
{
    [DataContract]
    internal partial class Weather
    {

        [DataMember(Name = "id")]
        public int Id { get; set; }

        //public string Main { get; set; }

        [DataMember(Name = "description")]
        public string Description { get; set; }

        //public string Icon { get; set; }
    }
}
