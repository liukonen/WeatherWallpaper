using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using WeatherWallpaper.Contracts.Abstractions;
using WeatherWallpaper.Contracts.Domain;
using WeatherWallpaper.Core.Services;
using WeatherWallpaper.Infrastructure.Locations;
using WeatherWallpaper.Infrastructure.Providers;
using WeatherWallpaper.Infrastructure.Services;
using WeatherWallpaper.Infrastructure.Themes;
using WeatherWallpaper.Infrastructure.Wallpaper;

namespace WeatherWallpaper.Desktop
{
    internal static class CompositionRoot
    {
        internal static MainApp CreateMainApp()
        {
            var localRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WeatherWallpaper");
            var settings = new YamlAppSettingsStore();
            var web = new HttpWebClient();
            var cache = new MemoryCacheAdapter();
            var clock = new SystemClock();
            var themes = new FileSystemThemeRepository(Path.Combine(localRoot, "Themes"), settings);
            var resolver = new ThemeResolver(themes);
            var solar = new SolarCalculator();
            var wallpaper = new Win32WallpaperChanger();
            var locations = new ILocationProvider[]
            {
                new SystemGeoLocationProvider(),
                new FlatFileLocationProvider(settings, Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                    "Resources", "us-zip-code-latitude-and-longitude.csv")),
                new IpLocationProvider(web, settings)
            };

            Func<string, IWeatherProvider> weatherFactory = id => DesktopProviderCatalog.CreateWeatherProvider(id, web, settings, cache);
            return new MainApp(new MainAppContext(settings, themes, resolver), solar, wallpaper, clock, locations,
                new DesktopIpConsent(SynchronizationContext.Current ?? new System.Windows.Forms.WindowsFormsSynchronizationContext()), weatherFactory);
        }

        private sealed class DesktopIpConsent : ILocationConsent
        {
            private readonly SynchronizationContext _uiContext;

            public DesktopIpConsent(SynchronizationContext uiContext)
            {
                _uiContext = uiContext ?? throw new ArgumentNullException(nameof(uiContext));
            }

            public bool AllowApproximateIpLocation()
            {
                var allowed = false;
                _uiContext.Send(_ =>
                {
                    allowed = System.Windows.Forms.MessageBox.Show(
                        "Approximate location uses your public IP address and sends it to a geolocation service. Continue?",
                        "Location privacy", System.Windows.Forms.MessageBoxButtons.YesNo,
                        System.Windows.Forms.MessageBoxIcon.Question) == System.Windows.Forms.DialogResult.Yes;
                }, null);
                return allowed;
            }
        }
    }

    internal static class DesktopProviderCatalog
    {
        internal static readonly IReadOnlyList<WeatherProviderChoice> WeatherProviders = new[]
        {
            new WeatherProviderChoice("open-meteo", "Open-Meteo (global)"),
            new WeatherProviderChoice("weather-gov", "Weather.gov (U.S.)"),
            new WeatherProviderChoice("open-weather", "OpenWeather")
        };

        internal static IWeatherProvider CreateWeatherProvider(string id, IWebClient web, IAppSettings settings, IMemoryCache cache)
        {
            switch (id)
            {
                case "weather-gov": return new CachingWeatherProvider(new NoaaWeatherProvider(web), cache);
                case "open-weather": return new CachingWeatherProvider(new OpenWeatherProvider(web, settings), cache);
                case "open-meteo": return new CachingWeatherProvider(new OpenMeteoWeatherProvider(web), cache);
                // Migrate saved settings that still select the retired MSN provider.
                case "msweather": return new CachingWeatherProvider(new OpenMeteoWeatherProvider(web), cache);
                default: throw new ArgumentException("Unknown weather provider id: " + id, nameof(id));
            }
        }
    }

    internal sealed class WeatherProviderChoice
    {
        internal WeatherProviderChoice(string id, string displayName)
        {
            Id = id;
            DisplayName = displayName;
        }

        internal string Id { get; }
        internal string DisplayName { get; }
    }
}
