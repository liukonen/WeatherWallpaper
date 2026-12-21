using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;

namespace WeatherDesktop.Infrastructure.Services
{
    /// <summary>
    /// Provides backward-compatible app-setting access backed by a per-user YAML file.
    /// Existing executable configuration settings are imported once on first access.
    /// </summary>
    public static class AppSettingsHandler
    {
        private static readonly YamlSettingsStore Store = new YamlSettingsStore(
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WeatherDesktop", "settings.yaml"),
            ReadLegacySettings);

        public static string Read(string key)
        {
            return Store.Read(key);
        }

        public static void Write(string key, string value)
        {
            Store.Write(key, value);
        }

        public static void Remove(string key)
        {
            Store.Remove(key);
        }

        public static string Weather
        {
            get { return Read("Weatherapp"); }
            set { Write("Weatherapp", value); }
        }

        public static string SunRiseSet
        {
            get { return Read("SunRiseSet"); }
            set { Write("SunRiseSet", value); }
        }

        public static string DeniedDays
        {
            get { return Read("DeniedDays"); }
            set { Write("DeniedDays", value); }
        }

        public static string DeniedHours
        {
            get { return Read("DeniedHours"); }
            set { Write("DeniedHours", value); }
        }

        public static string HourUpdate
        {
            get { return Read("HourUpdate"); }
            set { Write("HourUpdate", value); }
        }

        private static IDictionary<string, string> ReadLegacySettings()
        {
            var settings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                foreach (var key in ConfigurationManager.AppSettings.AllKeys)
                {
                    if (key != null)
                    {
                        settings[key] = ConfigurationManager.AppSettings[key];
                    }
                }
            }
            catch (ConfigurationErrorsException)
            {
                // A damaged legacy .config must not prevent initialization of the YAML store.
            }

            return settings;
        }
    }
}
