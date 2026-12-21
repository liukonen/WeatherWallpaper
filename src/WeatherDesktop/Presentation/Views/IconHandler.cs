using System;
using WeatherDesktop.Domain.Shared;
using WeatherDesktop.Infrastructure.Services;


namespace WeatherDesktop.Presentation.Views
{
    internal class IconHandler
    {
        const string AppPropertyName = "IconMode";

        public static IconThemeStyle Style
        {
            get => Enum.TryParse<IconThemeStyle>
                (AppSettingsHandler.Read(AppPropertyName), out IconThemeStyle style) ? style : IconThemeStyle.Light;
            set => AppSettingsHandler.Write(AppPropertyName, ((int)value).ToString());
        }

        public static bool IsLightMode(IconThemeStyle style, bool isNightMode)
        {
            switch (style)
            {
                case IconThemeStyle.Automatic: return (isNightMode);
                case IconThemeStyle.Reverse: return (!isNightMode);
                case IconThemeStyle.Dark: return false;
                default: return true;
            }
        
        }
    }
}
