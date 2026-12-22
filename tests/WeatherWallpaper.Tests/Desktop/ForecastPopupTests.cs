using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using FluentAssertions;
using WeatherWallpaper.Contracts.Domain;
using WeatherWallpaper.Desktop.Presentation.Views;
using Xunit;

namespace WeatherWallpaper.Tests.Desktop
{
    public class ForecastPopupTests
    {
        [Fact]
        public void ForecastRowsHaveUsableBoundsInsideTheScrollablePanel()
        {
            var forecasts = new List<WeatherForecast>
            {
                new WeatherForecast(DateTimeOffset.UtcNow, WeatherCondition.Clear, 20, 10, "Clear"),
                new WeatherForecast(DateTimeOffset.UtcNow.AddDays(1), WeatherCondition.Rain, 18, 9, "Rain"),
                new WeatherForecast(DateTimeOffset.UtcNow.AddDays(2), WeatherCondition.Cloudy, 16, 8, "Cloudy")
            };
            var result = new WallpaperRefreshResult(WallpaperMode.WeatherAndDayNight,
                ThemeSlotKey.ForDayNight(DayPeriod.Day), "test", string.Empty, null, forecasts);

            using (var popup = new ForecastPopup(result))
            {
                popup.CreateControl();
                popup.PerformLayout();
                var layout = popup.Controls.OfType<TableLayoutPanel>().Single();
                layout.PerformLayout();
                var forecastPanel = layout.GetControlFromPosition(0, 1) as FlowLayoutPanel;
                forecastPanel.Should().NotBeNull();
                forecastPanel!.PerformLayout();

                forecastPanel.Controls.Cast<Control>().Should().HaveCount(3);
                foreach (Control row in forecastPanel.Controls)
                {
                    row.Width.Should().BeGreaterThan(0);
                    row.Height.Should().BeGreaterThan(0);
                    row.Controls.OfType<Label>().Should().HaveCount(2);
                }
            }
        }
    }
}
