using System.Runtime.Serialization;


namespace WeatherDesktop.App.Services.External.SunRiseSet
{
    [DataContract]
    internal partial class SunRiseSetObject
    {

        [DataMember(Name = "results")]
        public Results Results { get; set; }

        [DataMember(Name = "status")]
        public string Status { get; set; }
    }
}
