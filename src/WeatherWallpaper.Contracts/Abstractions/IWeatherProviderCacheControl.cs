using WeatherWallpaper.Contracts.Domain;

namespace WeatherWallpaper.Contracts.Abstractions
{
    /// <summary>Allows an explicit user refresh to invalidate cached provider data.</summary>
    public interface IWeatherProviderCacheControl
    {
        void Invalidate(GeoPoint location);
    }
}
