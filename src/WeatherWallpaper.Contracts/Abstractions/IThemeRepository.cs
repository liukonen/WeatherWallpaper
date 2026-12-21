using System.Collections.Generic;
using WeatherWallpaper.Contracts.Domain;

namespace WeatherWallpaper.Contracts.Abstractions
{
    public interface IThemeRepository
    {
        ThemeCatalog Catalog { get; }
        ThemeManifest DefaultTheme { get; }
        ThemeManifest ActiveTheme { get; }
        IReadOnlyList<ThemeManifest> Themes { get; }
        string GetAssetPath(ThemeManifest theme, string relativePath);
        void SetActive(string themeId);
        void SetSlotImage(ThemeSlotKey key, string sourceImagePath);
        bool Unload(string themeId);
    }
}
