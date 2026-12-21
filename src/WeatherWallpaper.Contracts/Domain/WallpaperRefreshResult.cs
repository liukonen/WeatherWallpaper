using System.Collections.Generic;

namespace WeatherWallpaper.Contracts.Domain
{
    public sealed class WallpaperRefreshResult
    {
        public WallpaperRefreshResult(WallpaperMode mode, ThemeSlotKey slot, string themeId, string imagePath,
            WeatherSnapshot? weather, IReadOnlyList<WeatherForecast>? forecasts = null)
        {
            Mode = mode;
            Slot = slot;
            ThemeId = themeId;
            ImagePath = imagePath;
            Weather = weather;
            Forecasts = forecasts ?? new List<WeatherForecast>();
        }

        public WallpaperMode Mode { get; }
        public ThemeSlotKey Slot { get; }
        public string ThemeId { get; }
        public string ImagePath { get; }
        public WeatherSnapshot? Weather { get; }
        public IReadOnlyList<WeatherForecast> Forecasts { get; }
    }
}
