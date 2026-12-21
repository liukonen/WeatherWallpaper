using System.Drawing;
using WeatherDesktop.Domain.Shared;

namespace WeatherDesktop.Share
{
    /// <summary>
    /// Preserves the original public wallpaper API while forwarding to the presentation implementation.
    /// </summary>
    public sealed class Wallpaper
    {
        private Wallpaper() { }

        public enum Style : int
        {
            Tiled = 0,
            Centered = 1,
            Stretched = 2
        }

        public static void Set(string path, Style style)
        {
            Presentation.Views.Wallpaper.Set(path, (Presentation.Views.Wallpaper.Style)(int)style);
        }

        public static Icon GetWeatherIcon(SharedObjects.WeatherTypes weather, bool isDaytime, bool isLightTheme)
        {
            return Presentation.Views.Wallpaper.GetWeatherIcon(weather, isDaytime, isLightTheme);
        }
    }
}
