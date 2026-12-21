using System.Runtime.Serialization;


namespace WeatherDesktop.App.Services.External.SunRiseSet
{
        [DataContract]
        public partial class Results
    {

        [DataMember(Name = "sunrise")]
        public string Sunrise { get; set; }

        [DataMember(Name = "sunset")]
        public string Sunset { get; set; }

        [DataMember(Name = "solar_noon")]
        public string Solar_noon { get; set; }

        [DataMember(Name = "day_length")]
        public string Day_length { get; set; }

    }
}
