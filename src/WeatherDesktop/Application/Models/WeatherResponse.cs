using WeatherDesktop.Domain.Contracts;
using WeatherDesktop.Domain.Shared;

namespace WeatherDesktop.App.Models
{
    public class WeatherResponse : ISharedResponse
    {
		public SharedObjects.WeatherTypes WType { get; set; }
        public int Temp { get; set; }
        public string ForcastDescription { get; set; }
	}
}
