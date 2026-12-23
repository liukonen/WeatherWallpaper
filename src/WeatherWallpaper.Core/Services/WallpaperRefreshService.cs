using System;
using System.Collections.Generic;
using System.Linq;
using WeatherWallpaper.Contracts.Abstractions;
using WeatherWallpaper.Contracts.Domain;

namespace WeatherWallpaper.Core.Services
{
    public sealed class WallpaperRefreshService
    {
        private readonly IAppSettings _settings;
        private readonly IWeatherProvider? _weather;
        private readonly ISunWindowProvider _sun;
        private readonly ILocationConsentService _location;
        private readonly ThemeResolver _themes;
        private readonly IWallpaperChanger _wallpaper;
        private readonly IClock _clock;

        public WallpaperRefreshService(IAppSettings settings, IWeatherProvider? weather, ISunWindowProvider sun,
            ILocationConsentService location, ThemeResolver themes, IWallpaperChanger wallpaper, IClock clock)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _weather = weather;
            _sun = sun ?? throw new ArgumentNullException(nameof(sun));
            _location = location ?? throw new ArgumentNullException(nameof(location));
            _themes = themes ?? throw new ArgumentNullException(nameof(themes));
            _wallpaper = wallpaper ?? throw new ArgumentNullException(nameof(wallpaper));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        }

        public WallpaperRefreshResult Refresh(bool forceWeatherRefresh = false)
        {
            var now = _clock.Now;
            var mode = _settings.GetWallpaperMode();
            var location = _location.GetOrAcquireLocation();
            var sunWindow = _sun.GetSunWindow(location, now);
            var period = sunWindow.IsDay(now) ? DayPeriod.Day : DayPeriod.Night;
            WeatherSnapshot? snapshot = null;
            ThemeSlotKey slot;
            IReadOnlyList<WeatherForecast> forecasts = new List<WeatherForecast>();

            if (mode == WallpaperMode.DayNightOnly)
            {
                slot = ThemeSlotKey.ForDayNight(period);
            }
            else
            {
                if (_weather == null) throw new InvalidOperationException("Weather mode requires a configured weather provider.");
                if (forceWeatherRefresh && _weather is IWeatherProviderCacheControl cacheControl)
                    cacheControl.Invalidate(location);

                snapshot = _weather.GetCurrent(location, now);
                slot = ThemeSlotKey.ForWeather(snapshot.Condition, period);

                // Fetch 3-day forecast (best effort; failure does not break wallpaper refresh)
                try
                {
                    forecasts = _weather.GetForecast(location, now).ToList().AsReadOnly();
                }
                catch
                {
                    // If forecast fails, keep empty list
                }
            }

            var asset = _themes.Resolve(slot);
            _wallpaper.Apply(asset.ImagePath);
            return new WallpaperRefreshResult(mode, slot, asset.ThemeId, asset.ImagePath, snapshot, forecasts);
        }
    }
}
