using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace WeatherWallpaper.Contracts.Domain
{
    public sealed class ThemeCatalog
    {
        public ThemeCatalog(IDictionary<string, ThemeManifest> themes, string defaultThemeId, string activeThemeId)
        {
            Themes = new ReadOnlyDictionary<string, ThemeManifest>(themes.ToDictionary(pair => pair.Key, pair => pair.Value,
                System.StringComparer.OrdinalIgnoreCase));
            DefaultThemeId = defaultThemeId;
            ActiveThemeId = activeThemeId;
        }

        public IReadOnlyDictionary<string, ThemeManifest> Themes { get; }
        public string DefaultThemeId { get; }
        public string ActiveThemeId { get; }
        public ThemeManifest DefaultTheme => Themes[DefaultThemeId];
        public ThemeManifest ActiveTheme => Themes[ActiveThemeId];
    }
}
