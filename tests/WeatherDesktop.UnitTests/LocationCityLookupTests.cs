using System.Globalization;
using WeatherDesktop.Infrastructure.Services;
using Xunit;

namespace WeatherDesktop.UnitTests
{
    public class LocationCityLookupTests
    {
        [Fact]
        public void FindsNearestCityFromZipDataUsingInvariantCoordinates()
        {
            const string zipData = "71937;Cove;AR;34.398483;-94.39398;-6;1;34.398483,-94.39398";
            var originalCulture = CultureInfo.CurrentCulture;

            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");

                var city = LocationCityLookup.FindNearestCity(34.4, -94.4, zipData);

                Assert.Equal("Cove, AR", city);
            }
            finally
            {
                CultureInfo.CurrentCulture = originalCulture;
            }
        }

        [Fact]
        public void ReturnsNullWhenNoBundledCityIsNearby()
        {
            const string zipData = "71937;Cove;AR;34.398483;-94.39398;-6;1;34.398483,-94.39398";

            Assert.Null(LocationCityLookup.FindNearestCity(0, 0, zipData));
        }
    }
}
