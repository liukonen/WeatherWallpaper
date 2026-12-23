using System.Collections.Generic;
using WeatherWallpaper.Contracts.Domain;

namespace WeatherWallpaper.Tests.TestSupport
{
    internal static class TestThemes
    {
        internal static ThemeManifest Theme(string id, string displayName, string day = "day.png", string night = "night.png")
        {
            var fallbacks = new Dictionary<ThemeSlotKey, ThemeSlotKey[]>();
            foreach (WeatherCondition condition in System.Enum.GetValues(typeof(WeatherCondition)))
            {
                if (condition == WeatherCondition.Unknown) continue;
                foreach (DayPeriod period in System.Enum.GetValues(typeof(DayPeriod)))
                    fallbacks[ThemeSlotKey.ForWeather(condition, period)] = new[] { ThemeSlotKey.ForDayNight(period) };
            }
            return new ThemeManifest(id, displayName, new Dictionary<ThemeSlotKey, string>
            {
                [ThemeSlotKey.ForDayNight(DayPeriod.Day)] = day,
                [ThemeSlotKey.ForDayNight(DayPeriod.Night)] = night
            }, fallbacks);
        }
    }
}
