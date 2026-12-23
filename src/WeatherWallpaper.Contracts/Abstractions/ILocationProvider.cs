using WeatherWallpaper.Contracts.Domain;

namespace WeatherWallpaper.Contracts.Abstractions
{
    public interface ILocationProvider
    {
        string Id { get; }
        GeoPoint? TryGetLocation();
    }
}
