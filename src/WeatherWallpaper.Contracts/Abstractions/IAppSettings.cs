using WeatherWallpaper.Contracts.Domain;

namespace WeatherWallpaper.Contracts.Abstractions
{
    public interface IAppSettings
    {
        string? Get(string key);
        void Set(string key, string value);
        GeoPoint? GetLocation();
        void SetLocation(GeoPoint location);
        WallpaperMode GetWallpaperMode();
        void SetWallpaperMode(WallpaperMode mode);
    }
}
