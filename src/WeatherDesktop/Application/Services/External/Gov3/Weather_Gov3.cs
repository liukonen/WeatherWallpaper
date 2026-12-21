using WeatherDesktop.App.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using WeatherDesktop.Domain.Shared;
using WeatherDesktop.Infrastructure.Services;
using System.Windows.Forms;
using WeatherDesktop.Domain.Contracts;

namespace WeatherDesktop.App.Services.External.Gov3
{
    class GovWeather3 : ISharedWeatherinterface
    {
        
        private readonly string Gov_User = Properties.Resources.Gov3User;
        const int UpdateInterval = 60;
        private string httpResponseHourly;
        private string httpResponseDaily;
        private DateTime LastUpdated = DateTime.MinValue;
        Tuple<double, double> LatLong;
        private Exception _ThrownException = null;

        private Tuple<string, int, int> Grid;

        string ISharedInterface.Debug()
        {
            return new Dictionary<string, string>
            {
                { "Last updated", LastUpdated.ToString() }
            }.CompileDebug();
        }

        ISharedResponse ISharedInterface.Invoke()
        {
            if (MemCacheHandler.Instance.Exists(this.GetType().Name))  return MemCacheHandler.Instance.GetItem<WeatherResponse>(this.GetType().Name); 
            var response = new WeatherResponse();
            try
            {
                httpResponseHourly = WebHandler.Instance.CallSite($"https://api.weather.gov/gridpoints/{Grid.Item1}/{Grid.Item2},{Grid.Item3}/forecast/hourly", Gov_User);
                httpResponseDaily = WebHandler.Instance.CallSite($"https://api.weather.gov/gridpoints/{Grid.Item1}/{Grid.Item2},{Grid.Item3}/forecast", Gov_User);
                response = Transform(httpResponseDaily, httpResponseHourly);

                MemCacheHandler.Instance.SetItem(this.GetType().Name,response, UpdateInterval);
                LastUpdated = DateTime.Now;
                _ThrownException = null;
            }
            catch (WebException x) { return Failed(response, x); }
            catch (IOException x) { return Failed(response, x); }
            catch (System.Runtime.Serialization.SerializationException x) { return Failed(response, x); }
            catch (ArgumentException x) { return Failed(response, x); }
            catch (InvalidOperationException x) { return Failed(response, x); }
            catch (FormatException x) { return Failed(response, x); }
            catch (NullReferenceException x) { return Failed(response, x); }
            return response;
        }

        private WeatherResponse Failed(WeatherResponse response, Exception exception)
        {
            _ThrownException = exception;
            return response;
        }

        void ISharedInterface.Load()
        {
            LatLong = GetLocationProperty();
            Grid = LookUpPoints(LatLong);
        }

        public MenuItem[] SettingsItems() { return new MenuItem[] { ZipcodeHandler.ZipMenuItem }; }

        Exception ISharedInterface.ThrownException() { return _ThrownException; }



        private static WeatherResponse Transform(string Daily, string Hourly)
        {
            var response = new WeatherResponse();
            var item = JsonHandler.DeserializeObject(Hourly);
            var properties = JsonHandler.GetObject(item, "properties");
            var X = JsonHandler.GetFirst(properties, "periods") as IDictionary<string, object>;
            if (X == null) throw new System.Runtime.Serialization.SerializationException("Expected a forecast period object.");
            var shortDescription = JsonHandler.GetValue<string>(X, "shortForecast");
            response.Temp = JsonHandler.GetValue<int>(X, "temperature");
            response.ForcastDescription = DetailedForcast(Daily);
            response.WType = Convert(shortDescription);
            return response;
        }
        private static string DetailedForcast(string DailyForcast)
        {
            var item = JsonHandler.DeserializeObject(DailyForcast);
            var properties = JsonHandler.GetObject(item, "properties");
            var X = JsonHandler.GetFirst(properties, "periods") as IDictionary<string, object>;
            if (X == null) throw new System.Runtime.Serialization.SerializationException("Expected a forecast period object.");
            return JsonHandler.GetValue<string>(X, "detailedForecast");
        }

        private static SharedObjects.WeatherTypes Convert(string description)
        {
            if (description.ToLower().Contains("thunderstorm")) { return SharedObjects.WeatherTypes.ThunderStorm; }
            if (description.ToLower().Contains("partly cloudy")) { return SharedObjects.WeatherTypes.PartlyCloudy; }
            if (description.ToLower().Contains("snow")) { return SharedObjects.WeatherTypes.Snow; }
            if (description.ToLower().Contains("cloudy")) { return SharedObjects.WeatherTypes.Cloudy; }
            if (description.ToLower().Contains("rain")) { return SharedObjects.WeatherTypes.Rain; }
            if (description.ToLower().Contains("dust")) { return SharedObjects.WeatherTypes.Dust; }
            if (description.ToLower().Contains("Fog")) { return SharedObjects.WeatherTypes.Fog; }
            if (description.ToLower().Contains("frigid")) { return SharedObjects.WeatherTypes.Frigid; }
            if (description.ToLower().Contains("haze")) { return SharedObjects.WeatherTypes.Haze; }
            if (description.ToLower().Contains("hot")) { return SharedObjects.WeatherTypes.Hot; }
            if (description.ToLower().Contains("smoke")) { return SharedObjects.WeatherTypes.Smoke; }
            if (description.ToLower().Contains("windy")) { return SharedObjects.WeatherTypes.Windy; }
            return SharedObjects.WeatherTypes.Clear;
        }

        static Tuple<double, double> GetLocationProperty()
        {
            if (LatLongHandler.HasRecord() || IntialgetLatLong())
            { return new Tuple<double, double>(LatLongHandler.Lat, LatLongHandler.Lng); }
            return new Tuple<double, double>(0, 0);
        }

        static bool IntialgetLatLong()
        {
            var worked = false;
            if (MessageBox.Show(Properties.Messages.LatLongLookupMessageYesNo,
                Properties.Titles.LatLongNotSet, MessageBoxButtons.YesNo) == DialogResult.Yes)
            {
                var lat = Prompt("Latitude");
                var lon = Prompt("Longitude");
                LatLongHandler.Set(lat, lon);
                worked = true;
            }
            return worked;
        }

        private static double Prompt(string type)
            => double.Parse(InputHandler.InputBox(string.Format(Properties.Prompts.PleaseEnterYour_, type), type));

        private Tuple<string, int, int> LookUpPoints(Tuple<double, double> latLong)
        {
            var lookup = "GovWeather3Points";
            var latitude = latLong.Item1.ToString("R", CultureInfo.InvariantCulture);
            var longitude = latLong.Item2.ToString("R", CultureInfo.InvariantCulture);
            var cached = AppSettingsHandler.Read(lookup);
            var values = cached?.Split(',');

            // Cache coordinates together with the office and grid. Older builds stored only
            // X/Y and hard-coded MKX, so those values are intentionally refreshed.
            if (values != null && values.Length == 5 && values[0] == latitude && values[1] == longitude &&
                !string.IsNullOrWhiteSpace(values[2]) && int.TryParse(values[3], out var cachedX) &&
                int.TryParse(values[4], out var cachedY))
                return new Tuple<string, int, int>(values[2], cachedX, cachedY);

            var pointsResponse = WebHandler.Instance.CallSite(
                string.Format(CultureInfo.InvariantCulture, "https://api.weather.gov/points/{0},{1}", latitude, longitude),
                Gov_User);
            var response = JsonHandler.DeserializeObject(pointsResponse);
            var properties = JsonHandler.GetObject(response, "properties");
            var gridId = JsonHandler.GetValue<string>(properties, "gridId");
            var gridX = JsonHandler.GetValue<int>(properties, "gridX");
            var gridY = JsonHandler.GetValue<int>(properties, "gridY");
            if (string.IsNullOrWhiteSpace(gridId))
                throw new InvalidOperationException("The National Weather Service did not return a forecast grid for this location.");

            AppSettingsHandler.Write(lookup, string.Join(",", latitude, longitude, gridId,
                gridX.ToString(CultureInfo.InvariantCulture), gridY.ToString(CultureInfo.InvariantCulture)));
            return new Tuple<string, int, int>(gridId, gridX, gridY);
        }
    }
}

