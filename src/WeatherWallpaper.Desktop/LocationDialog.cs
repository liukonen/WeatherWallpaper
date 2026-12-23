using System;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using WeatherWallpaper.Contracts.Abstractions;
using WeatherWallpaper.Contracts.Domain;

namespace WeatherWallpaper.Desktop
{
    internal sealed class LocationDialog : Form
    {
        private const string LocationCaption = "Location";
        private readonly IAppSettings _settings;
        private readonly ILocationProvider[] _providers;
        private readonly ILocationConsent _consent;
        private readonly TextBox _latitude = new TextBox();
        private readonly TextBox _longitude = new TextBox();
        private readonly TextBox _zip = new TextBox();
        private readonly TextBox _city = new TextBox { ReadOnly = true, BorderStyle = BorderStyle.None };

        internal LocationDialog(IAppSettings settings, System.Collections.Generic.IEnumerable<ILocationProvider> providers,
            ILocationConsent consent)
        {
            _settings = settings;
            _providers = providers.ToArray();
            _consent = consent;
            Text = LocationCaption;
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false;
            MaximizeBox = false;
            ClientSize = new Size(440, 210);

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 2, RowCount = 6 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.Controls.Add(new Label { Text = "Latitude", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);
            layout.Controls.Add(_latitude, 1, 0);
            layout.Controls.Add(new Label { Text = "Longitude", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 1);
            layout.Controls.Add(_longitude, 1, 1);
            layout.Controls.Add(new Label { Text = "US ZIP code", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 2);
            layout.Controls.Add(_zip, 1, 2);
            layout.Controls.Add(new Label { Text = "City (IP)", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 3);
            layout.Controls.Add(_city, 1, 3);

            var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.LeftToRight };
            actions.Controls.Add(Button("Use Windows", (_, __) => UseProvider("system")));
            actions.Controls.Add(Button("Use IP", (_, __) => UseProvider("ip")));
            actions.Controls.Add(Button("Use ZIP", (_, __) => UseZip()));
            layout.Controls.Add(actions, 0, 4);
            layout.SetColumnSpan(actions, 2);

            var bottom = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft };
            var save = Button("Save coordinates", (_, __) => SaveManual());
            save.DialogResult = DialogResult.None;
            bottom.Controls.Add(save);
            var cancel = Button("Cancel", (_, __) => { DialogResult = DialogResult.Cancel; Close(); });
            bottom.Controls.Add(cancel);
            layout.Controls.Add(bottom, 0, 5);
            layout.SetColumnSpan(bottom, 2);

            Controls.Add(layout);
            AcceptButton = save;
            CancelButton = cancel;
            var existing = _settings.GetLocation();
            if (existing.HasValue)
            {
                _latitude.Text = existing.Value.Latitude.ToString("R", CultureInfo.InvariantCulture);
                _longitude.Text = existing.Value.Longitude.ToString("R", CultureInfo.InvariantCulture);
            }
            _zip.Text = _settings.Get("Location.ZipCode") ?? string.Empty;
        }

        private static Button Button(string text, EventHandler click)
        {
            var button = new Button { Text = text, AutoSize = true, Margin = new Padding(3) };
            button.Click += click;
            return button;
        }

        private void UseProvider(string id)
        {
            if (id == "ip" && !_consent.AllowApproximateIpLocation()) return;
            var provider = _providers.FirstOrDefault(candidate => candidate.Id == id);
            var location = provider?.TryGetLocation();
            if (!location.HasValue)
            {
                if (id == "system")
                {
                    MessageBox.Show("Windows location services are not available. Please enable location services in Windows Settings or use IP/ZIP instead.", LocationCaption,
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show("That location source did not return a valid location.", LocationCaption,
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                return;
            }
            SaveLocation(location.Value);
            // Show city name if IP provider was used
            if (id == "ip")
            {
                var city = _settings.Get("Location.IpCity");
                if (!string.IsNullOrEmpty(city))
                {
                    _city.Text = $"City: {city}";
                }
            }
        }

        private void UseZip()
        {
            var provider = _providers.FirstOrDefault(candidate => candidate.Id == "us-zip");
            if (provider == null) return;
            _settings.Set("Location.ZipCode", _zip.Text.Trim());
            var location = provider.TryGetLocation();
            if (!location.HasValue)
            {
                MessageBox.Show("That US ZIP code was not found in the bundled data.", LocationCaption,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            SaveLocation(location.Value);
        }

        private void SaveManual()
        {
            if (!double.TryParse(_latitude.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out var latitude) &&
                !double.TryParse(_latitude.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out latitude) ||
                !double.TryParse(_longitude.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out var longitude) &&
                !double.TryParse(_longitude.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out longitude))
            {
                MessageBox.Show("Enter valid latitude and longitude numbers.", LocationCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try { SaveLocation(new GeoPoint(latitude, longitude)); }
            catch (ArgumentOutOfRangeException exception)
            {
                MessageBox.Show(exception.Message, LocationCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void SaveLocation(GeoPoint location)
        {
            _settings.SetLocation(location);
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
