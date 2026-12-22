using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using WeatherWallpaper.Contracts.Domain;

namespace WeatherWallpaper.Desktop.Presentation.Views
{
    public sealed class ForecastPopup : Form
    {
        private readonly string _unit; // "F" or "C"
        private readonly List<Bitmap> _loadedBitmaps = new List<Bitmap>(); // Track loaded bitmaps for disposal
        
        public ForecastPopup(WallpaperRefreshResult currentResult, string unit = "F")
        {
            _unit = unit == "C" ? "C" : "F";

            var current = currentResult ?? new WallpaperRefreshResult(
                WallpaperMode.DayNightOnly, ThemeSlotKey.ForDayNight(DayPeriod.Day), "default", "", null);
            var forecasts = currentResult?.Forecasts ?? new List<WeatherForecast>();
            // Expanded: show all forecast days returned by the providers (not just 3)
            var dayRows = forecasts.ToList();

            Text = "WeatherWallpaper — Forecast";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            // Cap height to ~80% of the working area so long forecasts stay usable.
            var desiredHeight = 76 + dayRows.Count * 56;
            var maxHeight = (int)(Screen.PrimaryScreen.WorkingArea.Height * 0.8);
            ClientSize = new Size(380, Math.Min(desiredHeight, maxHeight));
            AutoScroll = dayRows.Count * 56 + 76 > maxHeight;
            Padding = new Padding(14);

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(0),
                Margin = new Padding(0)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62)); // header
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // scrollable forecast content
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40)); // OK

            layout.Controls.Add(CreateHeaderRow(current), 0, 0);

            var forecastPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Margin = new Padding(0)
            };
            if (dayRows.Count == 0)
            {
                forecastPanel.Controls.Add(new Label
                {
                    Text = "Forecast unavailable. Double-click again after a successful weather refresh.",
                    AutoSize = false,
                    Width = 330,
                    Height = 56,
                    TextAlign = ContentAlignment.MiddleCenter,
                    ForeColor = SystemColors.GrayText
                });
            }
            else
            {
                foreach (var day in dayRows)
                {
                    var row = CreateDayRow(day);
                    row.Width = 330;
                    forecastPanel.Controls.Add(row);
                }
            }
            layout.Controls.Add(forecastPanel, 0, 1);

            var okButton = new Button
            {
                Text = "OK",
                DialogResult = DialogResult.OK,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
                Height = 28,
                Width = 80
            };
            var buttonPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                Margin = new Padding(0)
            };
            buttonPanel.Controls.Add(okButton);
            layout.Controls.Add(buttonPanel, 0, 2);

            Controls.Add(layout);
            AcceptButton = okButton;
            CancelButton = okButton;
        }

        private string FormatTemp(double celsius) =>
            _unit == "F"
                ? $"{celsius * 9.0 / 5.0 + 32:N0}°F"
                : $"{celsius:N0}°C";

        private static string IconFileFor(WeatherCondition condition)
        {
            switch (condition)
            {
                case WeatherCondition.Clear: return "Dark-Clear_day.ico";
                case WeatherCondition.PartlyCloudy: return "Dark-PartlyCloudy_day.ico";
                case WeatherCondition.Cloudy:
                case WeatherCondition.Fog: return "Dark-cloudy.ico";
                case WeatherCondition.Drizzle:
                case WeatherCondition.Rain: return "Dark-raindrop.ico";
                case WeatherCondition.Snow: return "Dark-snowflake.ico";
                case WeatherCondition.Thunderstorm: return "Dark-Thunderstorm.ico";
                default: return "Dark-Frigid.ico"; // stock default icon when condition can't be mapped
            }
        }

private Image? LoadIconImage(string iconFileName)
        {
            try
            {
                var iconsDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Icons");
                var path = Path.Combine(iconsDir, iconFileName);
                if (!File.Exists(path))
                {
                    // Fall back to a stock default icon so the UI still renders something,
                    // allowing the user to navigate to settings to fix the source.
                    path = Path.Combine(iconsDir, "Dark-Frigid.ico");
                    if (!File.Exists(path))
                        return null;
                    iconFileName = "Dark-Frigid.ico";
                }
                // Icon is the proper loader for .ico files; ToBitmap detaches the
                // image from the file so the icon handle can be released safely.
                using (var icon = new Icon(path))
                {
                    var bitmap = icon.ToBitmap();
                    _loadedBitmaps.Add(bitmap); // Track for disposal
                    return bitmap;
                }
            }
            catch
            {
                return null;
            }
        }

        private Panel CreateDayRow(WeatherForecast forecast)
        {
            var panel = new Panel { Dock = DockStyle.Fill, Height = 56 };
            var iconImage = LoadIconImage(IconFileFor(forecast.Condition));
            var dateLabel = forecast.Date.Date;
            var todayAtForecastLocation = DateTimeOffset.UtcNow.ToOffset(forecast.Date.Offset).Date;
            var dayName = dateLabel == todayAtForecastLocation ? "Today" : dateLabel.ToString("ddd MMM d");

            if (iconImage != null)
            {
                panel.Controls.Add(new PictureBox
                {
                    Image = iconImage,
                    SizeMode = PictureBoxSizeMode.CenterImage,
                    Size = new Size(32, 32),
                    Location = new Point(8, 12)
                });
            }

            panel.Controls.Add(new Label
            {
                Text = dayName,
                Font = new Font(SystemFonts.DefaultFont.FontFamily, 10, FontStyle.Bold),
                Location = new Point(48, 6),
                AutoSize = true
            });
            panel.Controls.Add(new Label
            {
                Text = $"{forecast.Summary} • High {FormatTemp(forecast.HighCelsius)} / Low {FormatTemp(forecast.LowCelsius)}",
                Location = new Point(48, 28),
                AutoSize = true
            });

            return panel;
        }

        private Panel CreateHeaderRow(WallpaperRefreshResult current)
        {
            var panel = new Panel { Dock = DockStyle.Fill, Height = 62 };
            var weather = current?.Weather;
            var summary = weather?.Summary ?? "N/A";
            var temp = weather?.TemperatureCelsius.HasValue == true ? FormatTemp(weather.TemperatureCelsius.Value) : "—";
            var iconImage = weather != null ? LoadIconImage(IconFileFor(weather.Condition)) : null;

            if (iconImage != null)
            {
                panel.Controls.Add(new PictureBox
                {
                    Image = iconImage,
                    SizeMode = PictureBoxSizeMode.CenterImage,
                    Size = new Size(40, 40),
                    Location = new Point(8, 11)
                });
            }

            panel.Controls.Add(new Label
            {
                Text = "Current",
                Font = new Font(SystemFonts.DefaultFont.FontFamily, 10, FontStyle.Bold),
                Location = new Point(56, 8),
                AutoSize = true
            });
            panel.Controls.Add(new Label
            {
                Text = $"{summary}, {temp}",
                Location = new Point(56, 32),
                AutoSize = true
            });

            return panel;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                // Dispose all loaded bitmaps
                foreach (var bitmap in _loadedBitmaps)
                {
                    bitmap.Dispose();
                }
                _loadedBitmaps.Clear();
                
                base.Dispose(disposing);
            }
        }
    }
}
