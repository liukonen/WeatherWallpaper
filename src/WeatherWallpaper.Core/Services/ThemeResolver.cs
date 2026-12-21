using System;
using System.Collections.Generic;
using WeatherWallpaper.Contracts.Abstractions;
using WeatherWallpaper.Contracts.Domain;

namespace WeatherWallpaper.Core.Services
{
    public sealed class ResolvedThemeAsset
    {
        public ResolvedThemeAsset(string themeId, string imagePath)
        {
            ThemeId = themeId;
            ImagePath = imagePath;
        }

        public string ThemeId { get; }
        public string ImagePath { get; }
    }

    public sealed class ThemeResolver
    {
        private readonly IThemeRepository _themes;

        public ThemeResolver(IThemeRepository themes) => _themes = themes ?? throw new ArgumentNullException(nameof(themes));

        public ResolvedThemeAsset Resolve(ThemeSlotKey requested)
        {
            var active = _themes.ActiveTheme;
            var path = Find(active, requested);
            if (path != null) return new ResolvedThemeAsset(active.Id, _themes.GetAssetPath(active, path));

            var fallback = _themes.DefaultTheme;
            path = Find(fallback, requested) ?? Find(fallback, ThemeSlotKey.ForDayNight(requested.Period));
            if (path == null)
                throw new InvalidOperationException("The default theme must provide both day and night slots.");
            return new ResolvedThemeAsset(fallback.Id, _themes.GetAssetPath(fallback, path));
        }

        private static string? Find(ThemeManifest theme, ThemeSlotKey requested)
        {
            var visited = new HashSet<ThemeSlotKey>();
            var pending = new Queue<ThemeSlotKey>();
            pending.Enqueue(requested);
            while (pending.Count > 0)
            {
                var key = pending.Dequeue();
                if (!visited.Add(key)) continue;
                if (theme.Slots.TryGetValue(key, out var asset)) return asset;
                if (theme.Fallbacks.TryGetValue(key, out var configured))
                    foreach (var fallback in configured) pending.Enqueue(fallback);
            }
            return null;
        }
    }
}
