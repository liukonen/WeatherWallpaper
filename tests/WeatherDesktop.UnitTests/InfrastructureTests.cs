using System;
using System.Globalization;
using System.IO;
using WeatherDesktop.Domain.Shared;
using WeatherDesktop.Infrastructure.Data;
using WeatherDesktop.Infrastructure.Resources;
using WeatherDesktop.Infrastructure.Services;
using WeatherDesktop.Presentation.Views;
using Xunit;

namespace WeatherDesktop.UnitTests
{
    public class InfrastructureTests
    {
        [Fact]
        public void Geography_StoresCoordinates()
        {
            var geography = new Geography(34.398483, -94.39398);

            Assert.Equal(34.398483, geography.Latitude, 5);
            Assert.Equal(-94.39398, geography.Longitude, 5);
        }

        [Fact]
        public void ZipRowItem_ParsesDataRowsAndIgnoresHeader()
        {
            var originalCulture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
                var item = new ZipRowItem("71937;Cove;AR;34.398483;-94.39398;-6;1;34.398483,-94.39398");
                var header = new ZipRowItem("Zip;City;State;Latitude;Longitude;Timezone;Daylight savings time flag;geopoint");

                Assert.Equal("71937", item.Zipcode);
                Assert.Equal(34.398483, item.Latitude, 5);
                Assert.Equal(-94.39398, item.Longitude, 5);
                Assert.Equal(string.Empty, header.Zipcode);
            }
            finally
            {
                CultureInfo.CurrentCulture = originalCulture;
            }
        }

        [Fact]
        public void ZipRowItem_RejectsMalformedData()
        {
            Assert.Throws<IndexOutOfRangeException>(() => new ZipRowItem("12345;City"));
        }

        [Theory]
        [InlineData("12345", true)]
        [InlineData("01234", true)]
        [InlineData("1234", false)]
        [InlineData("123456", false)]
        [InlineData("+1234", false)]
        [InlineData("12A45", false)]
        [InlineData("１２３４５", false)]
        [InlineData(null, false)]
        public void ZipcodeHandler_RequiresFiveAsciiDigits(string zip, bool expected)
        {
            Assert.Equal(expected, ZipcodeHandler.IsValidZipCode(zip));
        }

        [Fact]
        public void FlatFileLookupData_IsEmbeddedInTheApplicationAssembly()
        {
            Assert.Contains("71937;Cove;AR;34.398483;-94.39398", ZipCodeItemsResources.ZipCodeItems);
        }

        [Fact]
        public void EmbeddedZipCodeResource_ContainsKnownRows()
        {
            Assert.Contains("71937;Cove;AR;34.398483;-94.39398", ZipCodeItemsResources.ZipCodeItems);
        }

        [Fact]
        public void WebHandler_IsSingletonAndRejectsMalformedUris()
        {
            Assert.Same(WebHandler.Instance, WebHandler.Instance);
            Assert.Throws<UriFormatException>(() => WebHandler.Instance.CallSite("not a valid URI with spaces"));
        }

        [Theory]
        [InlineData(IconThemeStyle.Light, false, true)]
        [InlineData(IconThemeStyle.Dark, true, false)]
        [InlineData(IconThemeStyle.Automatic, true, true)]
        [InlineData(IconThemeStyle.Automatic, false, false)]
        [InlineData(IconThemeStyle.Reverse, true, false)]
        [InlineData(IconThemeStyle.Reverse, false, true)]
        public void IconHandler_IsLightModeMatchesThemeSetting(IconThemeStyle style, bool isNight, bool expected)
        {
            Assert.Equal(expected, IconHandler.IsLightMode(style, isNight));
        }

        [Fact]
        public void ThemeHandler_SettingsItemsExposeSaveLoadAndImportWithoutOpeningDialogs()
        {
            var themesDirectory = Path.Combine(Environment.CurrentDirectory, "themes");
            var directoryAlreadyExisted = Directory.Exists(themesDirectory);

            try
            {
                var items = new ThemeHandler().SettingsItems();

                Assert.Equal(3, items.Length);
            }
            finally
            {
                if (!directoryAlreadyExisted && Directory.Exists(themesDirectory))
                    Directory.Delete(themesDirectory, false);
            }
        }
    }
}
