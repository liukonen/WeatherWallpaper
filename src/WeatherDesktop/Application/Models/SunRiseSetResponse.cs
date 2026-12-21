using System;
using WeatherDesktop.Domain.Contracts;

namespace WeatherDesktop.App.Models
{
    public class SunRiseSetResponse : ISharedResponse
    {
        public DateTime SunRise { get; set; }
        public DateTime SunSet { get; set; }
        public DateTime SolarNoon { get; set; }
        public string Status { get; set; }
    }
}
