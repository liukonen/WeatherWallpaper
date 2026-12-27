using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using WeatherWallpaper.Contracts.Abstractions;
using WeatherWallpaper.Contracts.Domain;
using WeatherWallpaper.Core.Services;
using WeatherWallpaper.Infrastructure.Locations;
using WeatherWallpaper.Infrastructure.Themes;
using WeatherWallpaper.Infrastructure.Wallpaper;
using WeatherWallpaper.Desktop.Presentation.Views;

namespace WeatherWallpaper.Desktop
{
    public sealed class MainApp : IDisposable
    {
        private const string WeatherProviderSetting = "Weather.Provider";
        private readonly IAppSettings _settings;
        private readonly FileSystemThemeRepository _themes;
        private readonly ThemeResolver _resolver;
        private readonly ISunWindowProvider _sun;
        private readonly IWallpaperChanger _wallpaper;
        private readonly IClock _clock;
        private readonly IReadOnlyList<ILocationProvider> _locations;
        private readonly ILocationConsent _locationConsent;
        private readonly Func<string, IWeatherProvider> _weatherFactory;
        private readonly NotifyIcon _notifyIcon;
        private readonly ContextMenuStrip _contextMenu;
        private readonly Timer _timer;
        private readonly Timer _wallpaperCheckTimer;
        private readonly Dictionary<string, Icon> _iconCache = new(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> _iconCacheKeys = new List<string>(); // Track keys for eviction
        private const int _iconCacheMaxEntries = 32;
        private string? _lastAppliedSnapshot;

        private void AddToIconCache(string path, Icon icon)
        {
            _iconCache[path] = icon;
            _iconCacheKeys.Add(path);
            
            // Evict old entries if we exceed max size
            while (_iconCacheKeys.Count > _iconCacheMaxEntries)
            {
                var oldKey = _iconCacheKeys[0];
                if (_iconCache.TryGetValue(oldKey, out var evictedIcon))
                {
                    _iconCache.Remove(oldKey);
                    evictedIcon.Dispose();
                }
                _iconCacheKeys.RemoveAt(0);
            }
        }
        private WallpaperRefreshResult _lastResult = new(WallpaperMode.DayNightOnly, ThemeSlotKey.ForDayNight(DayPeriod.Day), "default", "", null);
        private bool _disposed;
        private bool _refreshInProgress;

        public MainApp(MainAppContext context,
            ISunWindowProvider sun, IWallpaperChanger wallpaper, IClock clock,
            IEnumerable<ILocationProvider> locations, ILocationConsent locationConsent,
            Func<string, IWeatherProvider> weatherFactory)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            _settings = context.Settings;
            _themes = context.Themes;
            _resolver = context.Resolver;
            _sun = sun ?? throw new ArgumentNullException(nameof(sun));
            _wallpaper = wallpaper ?? throw new ArgumentNullException(nameof(wallpaper));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _locations = (locations ?? throw new ArgumentNullException(nameof(locations))).ToArray();
            _locationConsent = locationConsent ?? throw new ArgumentNullException(nameof(locationConsent));
            _weatherFactory = weatherFactory ?? throw new ArgumentNullException(nameof(weatherFactory));

            _contextMenu = new ContextMenuStrip();
            _contextMenu.Opening += ContextMenu_Opening;
            _notifyIcon = new NotifyIcon
            {
                Text = "WeatherWallpaper",
                ContextMenuStrip = _contextMenu
            };
            _notifyIcon.DoubleClick += NotifyIcon_DoubleClick;

            _timer = new Timer { Interval = 5 * 60 * 1000 };
            _timer.Tick += Timer_Tick;

            _wallpaperCheckTimer = new Timer { Interval = 30 * 1000 };
            _wallpaperCheckTimer.Tick += WallpaperCheck_Tick;
        }

        public void Start()
        {
            _notifyIcon.Visible = true;
            _ = RefreshWallpaper(showErrors: true);
            _timer.Start();
            _wallpaperCheckTimer.Start();
        }

        private void ContextMenu_Opening(object? sender, System.ComponentModel.CancelEventArgs e)
        {
            _contextMenu.Items.Clear();
            PopulateMenu();
            e.Cancel = false;
        }

        private void PopulateMenu()
        {
            _contextMenu.Items.Add(new ToolStripMenuItem("Refresh Now", null,
                (s, e) => _ = RefreshWallpaper(true, forceWeatherRefresh: true)));
            _contextMenu.Items.Add(new ToolStripMenuItem("Location...", null, (s, e) => EditLocation()));
            _contextMenu.Items.Add(new ToolStripSeparator());

            var settingsMenu = new ToolStripMenuItem("Settings");
            AddModeMenu(settingsMenu);
            AddWeatherProviderMenu(settingsMenu);
            AddThemeMenu(settingsMenu);
            AddThemeImageMenus(settingsMenu);
            AddTemperatureUnitMenu(settingsMenu);
            _contextMenu.Items.Add(settingsMenu);

            _contextMenu.Items.Add(new ToolStripSeparator());
            _contextMenu.Items.Add(new ToolStripMenuItem("About", null, (s, e) =>
            {
                var version = typeof(MainApp).Assembly.GetName().Version;
                var versionText = version == null ? string.Empty : $" {version.Major}.{version.Minor}";
                MessageBox.Show($"WeatherWallpaper{versionText}\nWeather-responsive desktop wallpapers", "About WeatherWallpaper",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }));
            _contextMenu.Items.Add(new ToolStripMenuItem("Exit", null, (s, e) => Application.Exit()));
        }

        private void AddModeMenu(ToolStripMenuItem settingsMenu)
        {
            var modeMenu = new ToolStripMenuItem("Wallpaper mode");
            foreach (WallpaperMode mode in Enum.GetValues(typeof(WallpaperMode)))
            {
                var label = mode == WallpaperMode.DayNightOnly ? "Day/Night Only (No Weather)" : "Weather + Day/Night";
                var item = new ToolStripMenuItem(label) { CheckOnClick = false, Checked = _settings.GetWallpaperMode() == mode };
                item.Click += (sender, args) =>
                {
                    _settings.SetWallpaperMode(mode);
                    _ = RefreshWallpaper(true);
                };
                modeMenu.DropDownItems.Add(item);
            }
            settingsMenu.DropDownItems.Add(modeMenu);
        }

        private void AddWeatherProviderMenu(ToolStripMenuItem settingsMenu)
        {
            var submenu = new ToolStripMenuItem("Weather provider");
            var selected = _settings.Get(WeatherProviderSetting) ?? "open-meteo";
            if (string.Equals(selected, "msweather", StringComparison.OrdinalIgnoreCase))
            {
                selected = "open-meteo";
                _settings.Set(WeatherProviderSetting, selected);
            }
            foreach (var provider in DesktopProviderCatalog.WeatherProviders)
            {
                var item = new ToolStripMenuItem(provider.DisplayName) { Checked = selected == provider.Id };
                item.Click += (sender, args) =>
                {
                    if (provider.Id == "open-weather") EditOpenWeatherKey();
                    _settings.Set(WeatherProviderSetting, provider.Id);
                    _ = RefreshWallpaper(true);
                };
                submenu.DropDownItems.Add(item);
            }
            settingsMenu.DropDownItems.Add(submenu);
        }

        private void AddThemeMenu(ToolStripMenuItem settingsMenu)
        {
            var submenu = new ToolStripMenuItem("Themes");
            foreach (var theme in _themes.Themes)
            {
                var item = new ToolStripMenuItem(theme.DisplayName) { Checked = theme.Id == _themes.ActiveTheme.Id };
                item.Click += (sender, args) =>
                {
                    _themes.SetActive(theme.Id);
                    _ = RefreshWallpaper(true);
                };
                submenu.DropDownItems.Add(item);
            }
            submenu.DropDownItems.Add(new ToolStripSeparator());
            submenu.DropDownItems.Add(new ToolStripMenuItem("Export active theme ZIP...", null, (sender, args) => ExportActiveTheme()));
            submenu.DropDownItems.Add(new ToolStripMenuItem("Import theme ZIP...", null, (sender, args) => ImportZipTheme()));
            submenu.DropDownItems.Add(new ToolStripMenuItem("Import legacy theme ZIP...", null, (sender, args) => ImportLegacyZipTheme()));
            submenu.DropDownItems.Add(new ToolStripMenuItem("Import legacy theme folder...", null, (sender, args) => ImportLegacyTheme()));
            submenu.DropDownItems.Add(new ToolStripMenuItem("Unload active theme", null, (sender, args) =>
            {
                if (_themes.ActiveTheme.Id != "default") _themes.Unload(_themes.ActiveTheme.Id);
                _ = RefreshWallpaper(true);
            }));
            settingsMenu.DropDownItems.Add(submenu);
        }

        private void AddTemperatureUnitMenu(ToolStripMenuItem settingsMenu)
        {
            var item = new ToolStripMenuItem("Use Fahrenheit (°F)")
            {
                CheckOnClick = true,
                Checked = GetUnitTemperature() == "F"
            };
            item.CheckedChanged += (sender, args) =>
            {
                SetUnitTemperature(item.Checked ? "F" : "C");
                _ = RefreshWallpaper(false);
            };
            settingsMenu.DropDownItems.Add(item);
        }

        private void AddThemeImageMenus(ToolStripMenuItem settingsMenu)
        {
            var images = new ToolStripMenuItem("Wallpaper images");
            AddPeriodImageMenu(images, DayPeriod.Day);
            AddPeriodImageMenu(images, DayPeriod.Night);
            settingsMenu.DropDownItems.Add(images);
        }

        private void AddPeriodImageMenu(ToolStripMenuItem parent, DayPeriod period)
        {
            var label = period == DayPeriod.Day ? "Day" : "Night";
            var periodMenu = new ToolStripMenuItem(label);
            var baseKey = ThemeSlotKey.ForDayNight(period);
            periodMenu.DropDownItems.Add(CreateImageAction("Day/Night fallback", baseKey));
            periodMenu.DropDownItems.Add(new ToolStripSeparator());
            foreach (WeatherCondition condition in Enum.GetValues(typeof(WeatherCondition)))
            {
                if (condition == WeatherCondition.Unknown) continue;
                periodMenu.DropDownItems.Add(CreateImageAction(DisplayCondition(condition), ThemeSlotKey.ForWeather(condition, period)));
            }
            parent.DropDownItems.Add(periodMenu);
        }

        private ToolStripMenuItem CreateImageAction(string displayName, ThemeSlotKey slot)
        {
            var item = new ToolStripMenuItem(displayName)
            {
                Tag = slot,
                Checked = _themes.ActiveTheme.Slots.ContainsKey(slot)
            };
            item.Click += (sender, args) =>
            {
                using (var dialog = new OpenFileDialog
                {
                    Filter = "Images (*.png;*.jpg;*.jpeg;*.bmp;*.gif)|*.png;*.jpg;*.jpeg;*.bmp;*.gif",
                    CheckFileExists = true,
                    Multiselect = false
                })
                {
                    if (dialog.ShowDialog() != DialogResult.OK) return;
                    _themes.SetSlotImage(slot, dialog.FileName);
                    _ = RefreshWallpaper(true);
                }
            };
            return item;
        }

        private void ImportZipTheme()
        {
            using (var dialog = new OpenFileDialog { Filter = "Theme ZIP (*.zip)|*.zip", CheckFileExists = true })
            {
                if (dialog.ShowDialog() != DialogResult.OK) return;
                try
                {
                    new ZipThemeImporter(_themes).Import(dialog.FileName);
                    _ = RefreshWallpaper(true);
                }
                catch (Exception exception) { ShowError(exception); }
            }
        }

        private void ExportActiveTheme()
        {
            using (var dialog = new SaveFileDialog
            {
                Filter = "Theme ZIP (*.zip)|*.zip",
                AddExtension = true,
                DefaultExt = "zip",
                FileName = _themes.ActiveTheme.Id + ".zip"
            })
            {
                if (dialog.ShowDialog() != DialogResult.OK) return;
                try { new ZipThemeExporter(_themes).Export(_themes.ActiveTheme.Id, dialog.FileName); }
                catch (Exception exception) { ShowError(exception); }
            }
        }

        private void ImportLegacyTheme()
        {
            using (var dialog = new FolderBrowserDialog())
            {
                if (dialog.ShowDialog() != DialogResult.OK) return;
                var folderName = Path.GetFileName(dialog.SelectedPath.TrimEnd(Path.DirectorySeparatorChar));
                var id = new string(folderName.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray()).Trim('-');
                if (string.IsNullOrWhiteSpace(id)) id = "legacy-theme";
                try
                {
                    new LegacyThemeImporter(_themes).ImportLegacyDirectory(dialog.SelectedPath, id, folderName);
                    _ = RefreshWallpaper(true);
                }
                catch (Exception exception) { ShowError(exception); }
            }
        }

        private void ImportLegacyZipTheme()
        {
            using (var dialog = new OpenFileDialog { Filter = "Legacy theme ZIP (*.zip)|*.zip", CheckFileExists = true })
            {
                if (dialog.ShowDialog() != DialogResult.OK) return;
                var displayName = Path.GetFileNameWithoutExtension(dialog.FileName);
                var id = new string(displayName.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray()).Trim('-');
                if (string.IsNullOrWhiteSpace(id)) id = "legacy-theme";
                try
                {
                    new LegacyThemeImporter(_themes).ImportLegacyArchive(dialog.FileName, id, displayName);
                    _ = RefreshWallpaper(true);
                }
                catch (Exception exception) { ShowError(exception); }
            }
        }

        private void EditOpenWeatherKey()
        {
            using (var dialog = new TextPromptDialog("OpenWeather API key", _settings.Get("OpenWeather.ApiKey") ?? string.Empty))
                if (dialog.ShowDialog() == DialogResult.OK) _settings.Set("OpenWeather.ApiKey", dialog.Value);
        }

        private void EditLocation()
        {
            using (var dialog = new LocationDialog(_settings, _locations, _locationConsent))
            {
                if (dialog.ShowDialog() == DialogResult.OK) _ = RefreshWallpaper(true);
            }
        }

        private string GetUnitTemperature()
        {
            var unit = _settings.Get("Unit.Temperature");
            return unit == "C" ? "C" : "F";
        }

        private void SetUnitTemperature(string unit)
        {
            _settings.Set("Unit.Temperature", unit);
        }

        private string BuildTrayText(WallpaperRefreshResult result)
        {
            var weather = result.Weather;
            var summary = weather?.Summary;
            if (weather?.TemperatureCelsius is double celsius)
            {
                var unit = GetUnitTemperature();
                var displayTemp = unit == "F" ? celsius * 9.0 / 5.0 + 32 : celsius;
                if (!string.IsNullOrEmpty(summary))
                {
                    return $"{summary}, {displayTemp:N0}°{unit}";
                }
                return $"{displayTemp:N0}°{unit}";
            }
            else if (!string.IsNullOrEmpty(summary))
            {
                return summary ?? "Weather";
            }
            return "Weather";
        }

        private async Task RefreshWallpaper(bool showErrors, bool forceWeatherRefresh = false)
        {
            if (_disposed || _refreshInProgress) return;

            _refreshInProgress = true;
            _contextMenu.Enabled = false;
            var requestLocation = false;
            try
            {
                var result = await runRefresh(forceWeatherRefresh);

                if (_disposed) return;
                ApplyRefreshResult(result);
            }
            catch (InvalidOperationException) when (_settings.GetLocation() == null && showErrors)
            {
                requestLocation = true;
            }
            catch (Exception exception)
            {
                if (!_disposed) ShowError(exception);
            }
            finally
            {
                _refreshInProgress = false;
                if (!_disposed) _contextMenu.Enabled = true;
            }

            if (requestLocation && !_disposed)
            {
                using (var dialog = new LocationDialog(_settings, _locations, _locationConsent))
                {
                    if (dialog.ShowDialog() == DialogResult.OK)
                        await RefreshWallpaper(true);
                }
            }
        }

        private async Task<WallpaperRefreshResult> runRefresh(bool forceWeatherRefresh) 
        {
            var mode = _settings.GetWallpaperMode();
            IWeatherProvider? provider = mode == WallpaperMode.DayNightOnly
                ? null
                : _weatherFactory(_settings.Get(WeatherProviderSetting) ?? "open-meteo");

            var location = new LocationConsentService(_settings, _locations, _locationConsent);
            var refresh = new WallpaperRefreshService(_settings, provider, _sun, location, _resolver, _wallpaper, _clock);
            return await Task.Run(() => refresh.Refresh(forceWeatherRefresh));
        }

        private void ApplyRefreshResult(WallpaperRefreshResult result)
        {
            _lastResult = result;
            if (_wallpaper is Win32WallpaperChanger changer)
            {
                _lastAppliedSnapshot = changer.LastAppliedSnapshot;
            }
            _notifyIcon.Text = result.Mode == WallpaperMode.DayNightOnly
                ? "WeatherWallpaper - " + result.Slot.Period
                : Truncate("WeatherWallpaper - " + BuildTrayText(result));
            UpdateTrayIcon(result);
        }

        private static string DisplayCondition(WeatherCondition condition)
        {
            switch (condition)
            {
                case WeatherCondition.PartlyCloudy: return "Partly cloudy";
                case WeatherCondition.Thunderstorm: return "Thunderstorm";
                default: return condition.ToString();
            }
        }

        private void Timer_Tick(object? sender, EventArgs e) => _ = RefreshWallpaper(false);
        private void WallpaperCheck_Tick(object? sender, EventArgs e)
        {
            if (_disposed) return;
            try
            {
                var current = _wallpaper.GetCurrentWallpaper();
                if (!string.IsNullOrEmpty(_lastAppliedSnapshot) && !string.IsNullOrEmpty(current) &&
                    !string.Equals(current, _lastAppliedSnapshot, StringComparison.OrdinalIgnoreCase))
                {
                    // Wallpaper was changed externally (e.g., after sleep/resume).
                    // Re-apply the desired wallpaper without forcing a weather refresh.
                    _ = RefreshWallpaper(false);
                }
            }
            catch
            {
                // Ignore check failures; the periodic refresh will still apply the correct wallpaper.
            }
        }
        private static string Truncate(string value) => value.Length <= 63 ? value : value.Substring(0, 63);
        private static void ShowError(Exception exception) => MessageBox.Show(exception.Message, "WeatherWallpaper", MessageBoxButtons.OK, MessageBoxIcon.Warning);

        private void UpdateTrayIcon(WallpaperRefreshResult result)
        {
            try
            {
                var iconPath = GetTrayIconFile(result.Weather?.Condition, result.Slot.Period);
                var icon = LoadIcon(iconPath) ?? LoadIcon("Martz90-Hex-Weather-2.ico");
                if (icon != null) _notifyIcon.Icon = icon;
            }
            catch
            {
                // If icon loading fails, keep existing icon
            }
        }

        private static string GetTrayIconFile(WeatherCondition? condition, DayPeriod period)
        {
            switch (condition)
            {
                case WeatherCondition.Clear:
                    return period == DayPeriod.Day ? "Clear_day.ico" : "Clear_night.ico";
                case WeatherCondition.PartlyCloudy:
                    return period == DayPeriod.Day ? "PartlyCloudy_day.ico" : "PartlyCloudy_night.ico";
                case WeatherCondition.Cloudy:
                case WeatherCondition.Fog:
                    return "cloudy.ico";
                case WeatherCondition.Drizzle:
                case WeatherCondition.Rain:
                    return "raindrop.ico";
                case WeatherCondition.Snow:
                    return "snowflake.ico";
                case WeatherCondition.Thunderstorm:
                    return "Thunderstorm.ico";
                default:
                    return "Clear_day.ico";
            }
        }

        private Icon? LoadIcon(string fileName)
        {
            var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Icons", fileName);
            if (!File.Exists(path)) return null;
            if (_iconCache.TryGetValue(path, out var cachedIcon)) return cachedIcon;

            var icon = new Icon(path);
            AddToIconCache(path, icon);
            return icon;
        }

        private void NotifyIcon_DoubleClick(object sender, EventArgs e)
        {
            try
            {
                var popup = new ForecastPopup(_lastResult, GetUnitTemperature());
                popup.ShowDialog();
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _timer.Stop();
            _timer.Tick -= Timer_Tick;
            _timer.Dispose();
            _wallpaperCheckTimer.Stop();
            _wallpaperCheckTimer.Dispose();
            _contextMenu.Opening -= ContextMenu_Opening;
            _contextMenu.Dispose();
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            // Dispose all cached icons to release native GDI handles
            foreach (var icon in _iconCache.Values)
            {
                icon.Dispose();
            }
            _iconCache.Clear();
            _iconCacheKeys.Clear();
            _disposed = true;
        }
    }

    public sealed class MainAppContext
    {
        public MainAppContext(IAppSettings settings, FileSystemThemeRepository themes, ThemeResolver resolver)
        {
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Themes = themes ?? throw new ArgumentNullException(nameof(themes));
            Resolver = resolver ?? throw new ArgumentNullException(nameof(resolver));
        }

        public IAppSettings Settings { get; }
        public FileSystemThemeRepository Themes { get; }
        public ThemeResolver Resolver { get; }
    }
}
