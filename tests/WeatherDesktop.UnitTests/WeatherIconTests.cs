using System;
using System.Linq;
using WeatherDesktop.Domain.Shared;
using WeatherDesktop.Share;
using Xunit;

namespace WeatherDesktop.UnitTests
{
    public class WeatherIconTests
    {
        [Fact]
        public void GetWeatherIcon_LoadsAnIconForEveryWeatherTypeAndStyle()
        {
            foreach (var weather in Enum.GetValues(typeof(SharedObjects.WeatherTypes))
                .Cast<SharedObjects.WeatherTypes>())
            {
                foreach (var isDaytime in new[] { false, true })
                {
                    foreach (var isLightTheme in new[] { false, true })
                    {
                        var icon = Wallpaper.GetWeatherIcon(weather, isDaytime, isLightTheme);

                        Assert.NotNull(icon);
                        Assert.True(icon.Width > 0);
                        Assert.True(icon.Height > 0);
                        using (var bitmap = icon.ToBitmap())
                        {
                            Assert.True(bitmap.Width > 0);
                            Assert.True(bitmap.Height > 0);
                        }
                    }
                }
            }
        }
    }
}
