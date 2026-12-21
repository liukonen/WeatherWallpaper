using System.Runtime.Serialization;
using System;
using System.Collections.ObjectModel;


namespace WeatherDesktop.App.Services.External.OpenWeather.Objects
{
    [DataContract]
    internal partial class OpenWeatherMapObject
    {

        [DataMember(Name = "coord")]
        public Coord Coord { get; set; }

        [DataMember(Name = "sys")]
        public Sys Sys { get; set; }

        [DataMember(Name = "weather")]
        private Collection<Weather> _weather = new Collection<Weather>();

        public Collection<Weather> Weather
        {
            get { return _weather; }
        }

        //public string Base { get; set; }

        [DataMember(Name = "main")]
        public Main Main { get; set; }

        //public Wind Wind { get; set; }

        //public Clouds Clouds { get; set; }

        //public Int64 Dt { get; set; }

        //public int Id { get; set; }

        //public string Name { get; set; }

        //public int Cod { get; set; }
    }
}
