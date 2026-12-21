using WeatherDesktop.App;
using WeatherDesktop.App.Models;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using WeatherDesktop.Domain.Contracts;
using WeatherDesktop.Domain.Shared;
using System.Linq;
using System.Globalization;
using WeatherDesktop.Infrastructure.Services;
using System.Reflection;
using System.Collections;
using System.Text;
using WeatherDesktop.Infrastructure.Data;

using WeatherDesktop.Presentation.Views;

namespace WeatherDesktop.Presentation
{
    internal sealed class AppShell : IDisposable
    {
        private static readonly IReadOnlyList<ProviderRegistration<ISharedWeatherinterface>> WeatherObjects = BuiltInProviders.Weather;
        private static readonly IReadOnlyList<ProviderRegistration<ISunRiseSetInterface>> SRSObjects = BuiltInProviders.SunriseSunset;
        private static readonly IReadOnlyList<ProviderRegistration<ILatLongInterface>> LatLongObjects = BuiltInProviders.Locations;

        #region constants
        const string cDay = "day-";
        const string cNight = "night-";
        #endregion

        #region global Objects
        private readonly NotifyIcon notifyIcon;
        private ISharedWeatherinterface g_Weather;
        private ISunRiseSetInterface g_SunRiseSet;
        private string g_WeatherProviderName;
        private string g_SunRiseSetProviderName;
        private readonly ThemeHandler Themes = new ThemeHandler();
        private Dictionary<string, string> g_ImageDictionary = new Dictionary<string, string>();
        private string g_CurrentWeatherType;
        private System.Windows.Forms.Timer _timer;
        BitArray DeniedHours = new BitArray(24);
        BitArray DeniedDays = new BitArray(7);

        #endregion

        #region Initialize icon and menu
        public AppShell()
        {
            try
            {
                DeclareGlobals();
                notifyIcon = new NotifyIcon();
                notifyIcon.DoubleClick += IconDoubleClick;
                notifyIcon.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                notifyIcon.ContextMenu = new ContextMenu(InitializeMenu());
                UpdateScreen(false);
                CreateTimer();
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        internal NotifyIcon NotifyIcon => notifyIcon;

        private MenuItem[] InitializeMenu() 
            => new MenuItem[] {
                new MenuItem(Properties.Menu.Settings, GetSettings()),
                new MenuItem(Properties.Menu.About, MenuAboutClick),
                new MenuItem(Properties.Menu.Exit, MenuExitClick)
            };

        private MenuItem[] GetSettings() => new MenuItem[] {
             new MenuItem("Location", LocationOptions()),
             new MenuItem("Weather", WeatherSettings()),
             new MenuItem("Sunrise / Sunset", SunRiseSetSettings()),
             new MenuItem("Appearance", AppearanceSettings()),
             new MenuItem("Schedule", ScheduleSettings())
         };

        private MenuItem[] WeatherSettings() => new MenuItem[]
        {
            new MenuItem("Select provider", Construct(WeatherObjects, g_WeatherProviderName, UpdateWeatherProvider_Event)),
            new MenuItem("Provider options", g_Weather.SettingsItems()),
            new MenuItem("Wallpaper images", GetWeatherMenuItems().ToArray())
        };

        private MenuItem[] SunRiseSetSettings() => new MenuItem[]
        {
            new MenuItem("Select provider", Construct(SRSObjects, g_SunRiseSetProviderName, UpdateSunRiseSetProvider_Event)),
            new MenuItem("Provider options", g_SunRiseSet.SettingsItems())
        };

        private MenuItem[] AppearanceSettings() => new MenuItem[]
        {
            new MenuItem(Properties.Menu.IconStyle, ThemeOptions()),
            new MenuItem(Properties.Menu.Themes, Themes.SettingsItems())
        };

        private MenuItem[] ScheduleSettings() => new MenuItem[]
        {
            new MenuItem(Properties.Menu.DeniedItems, new MenuItem[]
            {
                new MenuItem(Properties.Menu.DeniedHours, DenyedtHours_Event),
                new MenuItem(Properties.Menu.DeniedDays, DenyedDays_event)
            })
        };

        public MenuItem[] ThemeOptions()
            => Enum.GetNames(typeof(IconThemeStyle))
            .Select(x => new MenuItem(x, IconEventHandler) 
            { 
                Checked = (IconThemeStyle)Enum.Parse(typeof(IconThemeStyle), x) == IconHandler.Style 
            }).ToArray();

        private MenuItem[] LocationOptions()
        {
            var current = LatLongHandler.HasRecord()
                ? string.Format(CultureInfo.InvariantCulture, "Current: {0:F4}, {1:F4}", LatLongHandler.Lat, LatLongHandler.Lng)
                : "Current: not set";

            return new[]
            {
                new MenuItem(current) { Enabled = false },
                new MenuItem("Pull latitude/longitude from system", LocationFromWindows_Event),
                new MenuItem("Pull latitude/longitude from IP", LocationFromIp_Event),
                new MenuItem("Pull from US ZIP code", LocationFromZip_Event),
                new MenuItem("Set latitude/longitude manually", LocationManual_Event)
            };
        }

        private MenuItem[] Construct<T>(IEnumerable<ProviderRegistration<T>> providers, string selected, EventHandler onSelect)
            => providers.Select(provider => new MenuItem(provider.Name, onSelect) { Checked = provider.Name == selected }).ToArray();

        private IEnumerable<MenuItem> GetWeatherMenuItems()
        => new String[] {cDay, cNight }.SelectMany(
                x => Enum.GetNames(typeof(SharedObjects.WeatherTypes))
                .Select(y => 
                    new MenuItem(x + y, MenuItemClick) 
                    { Checked = g_ImageDictionary.ContainsKey(x + y) } 
                ));
        #endregion

        #region Event Handlers

        private void IconEventHandler(object sender, EventArgs e)
        {
            Enum.TryParse<IconThemeStyle>(((MenuItem)sender).Text, out IconThemeStyle style);
            IconHandler.Style = style;
            UpdateScreen(true);
        }

        private void LocationFromWindows_Event(object sender, EventArgs e)
        {
            double latitude;
            double longitude;
            if (!TryGetWindowsCoordinates(out latitude, out longitude))
            {
                MessageBox.Show("Windows location is unavailable. Choose IP, ZIP code, or manual coordinates.",
                    "Location", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            ApplyLocation(latitude, longitude, "Windows location", LocationCityLookup.FindNearestCity(latitude, longitude), true);
        }

        private void LocationFromIp_Event(object sender, EventArgs e)
        {
            double latitude;
            double longitude;
            string city;
            if (!TryGetIpCoordinates(out latitude, out longitude, out city))
            {
                MessageBox.Show("The IP location lookup failed. Choose another location source.",
                    "Location", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            ApplyLocation(latitude, longitude, "IP lookup (approximate)", city, false);
        }

        private void LocationFromZip_Event(object sender, EventArgs e)
        {
            var zip = ZipcodeHandler.GetZip();
            if (string.IsNullOrWhiteSpace(zip)) return;

            var lookup = new OpenDataFlatFileLookup();
            if (!lookup.worked())
            {
                MessageBox.Show("That ZIP code was not found in the bundled lookup data.",
                    "Location", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            ApplyLocation(lookup.Latitude(), lookup.Longitude(), "US ZIP code " + zip,
                LocationCityLookup.FindNearestCity(lookup.Latitude(), lookup.Longitude()), false);
        }

        private void LocationManual_Event(object sender, EventArgs e)
        {
            try
            {
                var latitude = PromptCoordinate("Latitude", Properties.Titles.LatLongNotSet, -90, 90);
                var longitude = PromptCoordinate("Longitude", Properties.Titles.LatLongNotSet, -180, 180);
                ApplyLocation(latitude, longitude, "manual coordinates",
                    LocationCityLookup.FindNearestCity(latitude, longitude), true);
            }
            catch (OperationCanceledException)
            {
                // Cancel leaves the current location unchanged.
            }
        }

        private bool TryGetWindowsCoordinates(out double latitude, out double longitude)
        {
            latitude = 0;
            longitude = 0;
            try
            {
                var providerRegistration = LatLongObjects == null
                    ? null
                    : LatLongObjects.FirstOrDefault(item => item.Name == "SystemLatLong");
                if (providerRegistration == null) return false;

                var provider = providerRegistration.Create();
                if (!provider.worked()) return false;
                latitude = provider.Latitude();
                longitude = provider.Longitude();
                return IsValidLatitude(latitude) && IsValidLongitude(longitude);
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }

        private static bool TryGetIpCoordinates(out double latitude, out double longitude, out string city)
        {
            latitude = 0;
            longitude = 0;
            city = null;
            try
            {
                return IpLocationLookup.TryGetCurrentLocation(out latitude, out longitude, out city);
            }
            catch (System.Net.WebException) { return false; }
            catch (IOException) { return false; }
            catch (System.Runtime.Serialization.SerializationException) { return false; }
            catch (InvalidOperationException) { return false; }
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Design", "CA1031:DoNotCatchGeneralExceptionTypes")]
        private void ApplyLocation(double latitude, double longitude, string source, string city, bool cityIsEstimated)
        {
            try
            {
                PersistLocation(latitude, longitude);
                TryLoad(g_Weather);
                TryLoad(g_SunRiseSet);
                UpdateScreen(true);
                notifyIcon.ContextMenu = new ContextMenu(InitializeMenu());
                NotifyLocationSet(source, city, cityIsEstimated);
            }
            catch (Exception exception)
            {
                ErrorHandler.Send(exception);
                MessageBox.Show("The location could not be saved: " + exception.Message,
                    "Location", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static void NotifyLocationSet(string source, string city, bool cityIsEstimated)
        {
            var message = string.IsNullOrWhiteSpace(city)
                ? "Latitude and longitude were saved using " + source + "; a city name was unavailable."
                : "Latitude and longitude were set for " + city + " using " + source +
                  (cityIsEstimated ? " (nearby city estimate)." : ".");

            MessageBox.Show(message, "Location", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        private void MenuItemClick(object sender, EventArgs e)
        {
            var Name = ((MenuItem)sender).Text;
            var openFileDialog1 = new OpenFileDialog
            {
                Filter = "jpeg (*.jpg)|*.jpg|Portable Network Graphics (*.png)|*.png",
                FilterIndex = 1,
                RestoreDirectory = true,
                Title = Name
            };

            if (openFileDialog1.ShowDialog() == DialogResult.OK)
            {
                AppSettingsHandler.Write(Name, openFileDialog1.FileName);
                g_ImageDictionary.AddOrUpdate(Name, openFileDialog1.FileName);
                UpdateScreen(true);
                notifyIcon.ContextMenu = new ContextMenu(InitializeMenu());
            }
        }

        private void MenuAboutClick(object sender, EventArgs e)
        {
            var Name = this.GetType().Assembly.GetName().Name;
            var message = new StringBuilder();
            message.AppendLine(ExtractFromAssembly<AssemblyDescriptionAttribute>(this).Description)
                .Append(Environment.NewLine)
                .AppendLine("Version: " + this.GetType().Assembly.GetName().Version.ToString())
                .AppendLine("Copywrite: " + ExtractFromAssembly<AssemblyCopyrightAttribute>(this).Copyright)
                .Append(Environment.NewLine)
                .Append(ExtractInfo(g_Weather)).Append(ExtractInfo(g_SunRiseSet));
            MessageBox.Show(message.ToString(), Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void MenuExitClick(object sender, EventArgs e) => Application.Exit(); 
        private void IconDoubleClick(object sender, EventArgs e) 
            => MessageBox.Show(((WeatherResponse)(g_Weather).Invoke()).ForcastDescription); 

        private void OnTimedEvent(object sender, EventArgs e) => UpdateScreen(false);

        private void DenyedtHours_Event(object sender, EventArgs e)
            => PromptBitArray(24, DeniedHours, Properties.Prompts.CSVForHours, Properties.Titles.EnterHours);
        

        private void DenyedDays_event(object sender, EventArgs e)
            => PromptBitArray(7, DeniedDays, Properties.Prompts.CSVForDays, Properties.Titles.EnterDays);
        
        private static BitArray PromptBitArray(int sizeOfArray, BitArray original, string message, string title)
        {
            var ValuesCSV = InputHandler.InputBox(message, title, string.Join(",", original.SelectedIndexs()));
            var values = new List<int>();
            if (!string.IsNullOrEmpty(ValuesCSV)) values.AddRange(ValuesCSV.Split(',').Select(x => int.Parse(x)));
            return new BitArray(sizeOfArray, false).SetRange(values, true);
        }

        private void UpdateWeatherProvider_Event(object sender, EventArgs e)
        {
            var name = ((MenuItem)sender).Text;
            AppSettingsHandler.Weather = name;
            g_Weather = GetByName(WeatherObjects, name);
            g_WeatherProviderName = name;
            if (g_Weather != null) TryLoad(g_Weather);
            RefreshContextMenu();
        }

        private void UpdateSunRiseSetProvider_Event(object sender, EventArgs e)
        {
            var name = ((MenuItem)sender).Text;
            AppSettingsHandler.SunRiseSet = name;
            g_SunRiseSet = GetByName(SRSObjects, name);
            g_SunRiseSetProviderName = name;
            if (g_SunRiseSet != null) TryLoad(g_SunRiseSet);
            RefreshContextMenu();
        }

        private void RefreshContextMenu() => notifyIcon.ContextMenu = new ContextMenu(InitializeMenu());

        #endregion

        #region Private Functions
        
        private static T GetByName<T>(IEnumerable<ProviderRegistration<T>> providers, string name)
        {
            var provider = providers.FirstOrDefault(item => item.Name == name);
            return provider == null ? default(T) : provider.Create();
        }

        private static string GetProviderName<T>(IEnumerable<ProviderRegistration<T>> providers, T instance)
        {
            if (ReferenceEquals(instance, null)) return null;
            var provider = providers.FirstOrDefault(item => item.ImplementationType == instance.GetType());
            return provider == null ? null : provider.Name;
        }

        private string ExtractInfo(ISharedInterface Item)
        {
            var name = $"{Item.GetType().Assembly.GetName().Name} {Item}";
            var builder = new StringBuilder(name + Environment.NewLine);
            return builder.Append('_', name.Length).Append(Environment.NewLine)
            .AppendLine("Copyright: " + ExtractFromAssembly<AssemblyCopyrightAttribute>(g_Weather).Copyright)
            .AppendLine($"Version: {g_Weather.GetType().Assembly.GetName().Version}")
            .AppendLine("Debug Info: " + Item.Debug()).Append(Environment.NewLine).ToString();
        }

        private static T ExtractFromAssembly<T>(object From) => (T)From.GetType().Assembly.GetCustomAttributes(typeof(T), false)[0];

        private void UpdateScreen(Boolean overrideImage)
        {
            if (!(DeniedDays[(int)DateTime.Now.DayOfWeek] || DeniedHours[DateTime.Now.Hour]))
            {
                var weather = (WeatherResponse)g_Weather.Invoke();
                var sunriseSet = (SunRiseSetResponse)g_SunRiseSet.Invoke();
                
                var currentTime = DateTime.Now.TimeOfDay.Between(sunriseSet.SunRise.TimeOfDay, sunriseSet.SunSet.TimeOfDay)
                    ? cDay : cNight;
     
                var weatherType = Enum.GetName(typeof(SharedObjects.WeatherTypes), weather.WType);
                notifyIcon.Text = $"{weatherType} {weather.Temp}";
                var currentWeatherType = currentTime + weatherType;
                if (string.IsNullOrWhiteSpace(g_CurrentWeatherType) || currentWeatherType != g_CurrentWeatherType || overrideImage)
                {
                    g_CurrentWeatherType = currentWeatherType;
                    var IconStyle = IconHandler.Style;
                    var isDay = (currentTime == cDay);
                    notifyIcon.Icon = Wallpaper.GetWeatherIcon(weather.WType, isDay, IconHandler.IsLightMode(IconStyle, !isDay));
                    if (g_ImageDictionary.ContainsKey(currentWeatherType))
                    {
                        try { Wallpaper.Set(g_ImageDictionary[currentWeatherType], Wallpaper.Style.Stretched);}
                        catch (Exception x) { MessageBox.Show(x.ToString()); }
                    }
                }
            }
            if (Themes.RefreshMenu)
            {
                notifyIcon.ContextMenu = new ContextMenu(InitializeMenu());
            }
        }


        private void DeclareGlobals()
        {
            EnsureLocation();

            if (!string.IsNullOrWhiteSpace(AppSettingsHandler.Weather) &&
                !WeatherObjects.Any(provider => provider.Name == AppSettingsHandler.Weather))
                AppSettingsHandler.Remove("Weatherapp");
            if (!string.IsNullOrWhiteSpace(AppSettingsHandler.SunRiseSet) &&
                !SRSObjects.Any(provider => provider.Name == AppSettingsHandler.SunRiseSet))
                AppSettingsHandler.Remove("SunRiseSet");

            g_Weather = (from v in PullByPrefered(WeatherObjects, AppSettingsHandler.Weather, BuiltInProviders.DefaultWeather)
                         where TryLoad(v) select v).FirstOrDefault();
            g_SunRiseSet = (from v in PullByPrefered(SRSObjects, AppSettingsHandler.SunRiseSet, BuiltInProviders.DefaultSunriseSunset)
                            where TryLoad(v) select v).FirstOrDefault();

            if (g_Weather == null)
                throw new InvalidOperationException("No usable weather provider is available.");
            if (g_SunRiseSet == null)
                throw new InvalidOperationException("No usable sunrise/sunset provider is available.");

            g_WeatherProviderName = GetProviderName(WeatherObjects, g_Weather);
            g_SunRiseSetProviderName = GetProviderName(SRSObjects, g_SunRiseSet);

            UpdateImageCache();
            UpdateDeniedList();
        }

        private void EnsureLocation()
        {
            if (LatLongHandler.HasRecord()) return;

            double latitude;
            double longitude;
            if (TryGetWindowsCoordinates(out latitude, out longitude))
            {
                PersistLocation(latitude, longitude);
                NotifyLocationSet("Windows location", LocationCityLookup.FindNearestCity(latitude, longitude), true);
                return;
            }

            // Windows location is commonly disabled on desktops; IP location is a coarse fallback.
            string city;
            if (TryGetIpCoordinates(out latitude, out longitude, out city))
            {
                PersistLocation(latitude, longitude);
                NotifyLocationSet("IP lookup (approximate)", city, false);
                return;
            }

            latitude = PromptCoordinate("Latitude", Properties.Titles.LatLongNotSet, -90, 90);
            longitude = PromptCoordinate("Longitude", Properties.Titles.LatLongNotSet, -180, 180);
            PersistLocation(latitude, longitude);
        }

        private static void PersistLocation(double latitude, double longitude)
        {
            LatLongHandler.Set(latitude, longitude);
            if (!LatLongHandler.HasRecord())
                throw new InvalidOperationException("The location could not be saved to the YAML settings file.");
        }

        private static double PromptCoordinate(string coordinateName, string title, double minimum, double maximum)
        {
            while (true)
            {
                var input = InputHandler.InputBox(
                    string.Format(Properties.Prompts.PleaseEnterYour_, coordinateName),
                    title);

                if (string.IsNullOrWhiteSpace(input))
                    throw new OperationCanceledException("Initial location entry was canceled.");

                double value;
                if ((double.TryParse(input, NumberStyles.Float, CultureInfo.CurrentCulture, out value) ||
                     double.TryParse(input, NumberStyles.Float, CultureInfo.InvariantCulture, out value)) &&
                    !double.IsNaN(value) && !double.IsInfinity(value) && value >= minimum && value <= maximum)
                {
                    return value;
                }

                MessageBox.Show(string.Format("Enter a valid {0} between {1} and {2}.", coordinateName, minimum, maximum),
                    title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private static bool IsValidLatitude(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value) && value >= -90 && value <= 90;
        }

        private static bool IsValidLongitude(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value) && value >= -180 && value <= 180;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Design", "CA1031:DoNotCatchGeneralExceptionTypes")]
        private static bool TryLoad(ISharedInterface item)
        {
            try{item.Load(); return true;}catch (Exception x){ ErrorHandler.Send(x); return false; }
        }

        private IEnumerable<T> PullByPrefered<T>(IEnumerable<ProviderRegistration<T>> providers, string preferred, string defaultProvider)
        {
            var preferredName = providers.Any(provider => provider.Name == preferred)
                ? preferred
                : defaultProvider;

            var ordered = providers.OrderBy(provider =>
            {
                if (provider.Name == preferredName) return 0;
                if (provider.Name.StartsWith("Mock", StringComparison.Ordinal)) return int.MaxValue;
                return 1;
            });

            foreach (var provider in ordered)
            {
                // OpenWeatherMap is the worldwide fallback; do not prompt for credentials
                // during automatic provider selection when the user has not configured it.
                if (provider.Name == "OpenWeatherMap" && provider.Name != preferredName &&
                    string.IsNullOrWhiteSpace(EncryptedAppSettingsHandler.Read("OpenWeatherMap.APIKey")))
                    continue;

                yield return provider.Create();
            }
        }
        #region Support functions to reduce complexity
        private void UpdateDeniedList()
        {
            int.TryParse(AppSettingsHandler.DeniedHours, out int intDenyedHours);
            int.TryParse(AppSettingsHandler.DeniedDays, out int intDenyedDays);
            DeniedHours = intDenyedHours.ToBitArray();
            DeniedDays = intDenyedDays.ToBitArray();
        }
        private void CreateTimer()
        {
            _timer = new System.Windows.Forms.Timer { Interval = 3000 };
            _timer.Tick += new EventHandler(OnTimedEvent);
            _timer.Start();
        }
        private void UpdateImageCache()
        {
            var nightday = new string[] { cDay, cNight };
            g_ImageDictionary = Enum.GetNames(typeof(SharedObjects.WeatherTypes))
                .SelectMany(x => 
                   from y in nightday
                   let Item = AppSettingsHandler.Read(y+x)
                   where (!string.IsNullOrEmpty(Item))
                   select new Tuple<string, string>(y+x, Item))
                .ToDictionary(tkey => tkey.Item1, tvalue=> tvalue.Item2);
        }
        #endregion
        #region IDisposable Support
        private bool disposedValue = false;

        public void Dispose()
        {
            if (!disposedValue)
            {
                if (_timer != null)
                {
                    _timer.Stop();
                    _timer.Tick -= OnTimedEvent;
                    _timer.Dispose();
                    _timer = null;
                }

                if (notifyIcon != null)
                {
                    notifyIcon.Visible = false;
                    notifyIcon.Dispose();
                }

                disposedValue = true;
            }
        }
        #endregion
        #endregion
    }
}
