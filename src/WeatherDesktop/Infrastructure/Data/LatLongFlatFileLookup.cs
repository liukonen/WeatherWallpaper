using WeatherDesktop.Domain.Shared;
using WeatherDesktop.Domain.Contracts;
using System.Linq;
using System.IO;
using WeatherDesktop.Infrastructure.Services;
using System.Collections.Generic;

namespace WeatherDesktop.Infrastructure.Data
{
    public class OpenDataFlatFileLookup : ILatLongInterface
    {
        private bool _worked;
        private Geography Geography;

        public double Latitude() => Geography == null ? 0 : Geography.Latitude;

        public double Longitude() => Geography == null ? 0 : Geography.Longitude;

        public bool worked() => _worked;

        public OpenDataFlatFileLookup()
        {
            string Zip = ZipcodeHandler.Rawzip;
            if (string.IsNullOrEmpty(Zip)) return;

            Geography = (from string item
                     in ReadLines(WeatherDesktop.Infrastructure.Resources.ZipCodeItemsResources.ZipCodeItems)
                          let Z = new ZipRowItem(item)
                          where Z.Zipcode == Zip
                          select new Geography(Z.Latitude, Z.Longitude)).FirstOrDefault();
            _worked = (Geography != null);
        }

        private static IEnumerable<string> ReadLines(string MassiveString)
        {
            string line;
            using (var reader = new StringReader(MassiveString))
                while ((line = reader.ReadLine()) != null) yield return line;
        }
    }

  
}
