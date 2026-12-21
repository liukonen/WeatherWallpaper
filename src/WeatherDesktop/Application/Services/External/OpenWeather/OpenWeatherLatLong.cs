using WeatherDesktop.Domain.Contracts;

namespace WeatherDesktop.App.Services.External.OpenWeather
{
    class OpenWeatherLatLong : OpenWeatherApiBase, ILatLongInterface
    {
        public override void Load() => Invoke();
        public double Latitude() => (Response != null) ? Response.Coord.Lat: 0; 
        public double Longitude() => (Response != null) ? Response.Coord.Lon: 0; 
        public bool worked() => (Response != null && Response.Coord != null); 
        public override string Debug() => base.Debug();       
    }
}
