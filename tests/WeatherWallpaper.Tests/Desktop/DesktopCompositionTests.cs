using System;
using System.Linq;
using FluentAssertions;
using Moq;
using WeatherWallpaper.Contracts.Abstractions;
using WeatherWallpaper.Desktop;
using Xunit;

namespace WeatherWallpaper.Tests.Desktop
{
    public class DesktopCompositionTests
    {
        [Fact]
        public void CompositionCatalogNamesAllShippedWeatherProvidersWithFriendlyLabels()
        {
            DesktopProviderCatalog.WeatherProviders.Select(provider => provider.Id)
                .Should().Equal("open-meteo", "weather-gov", "open-weather");
            DesktopProviderCatalog.WeatherProviders.Select(provider => provider.DisplayName)
                .Should().Contain("Open-Meteo (global)").And.Contain("Weather.gov (U.S.)").And.Contain("OpenWeather");
        }

        [Theory]
        [InlineData("open-meteo", "open-meteo")]
        [InlineData("weather-gov", "weather-gov")]
        [InlineData("open-weather", "open-weather")]
        public void CompositionRootCreatesEachProviderWithoutNetworkCalls(string id, string expectedId)
        {
            var web = new Mock<IWebClient>(MockBehavior.Strict);
            var settings = new Mock<IAppSettings>(MockBehavior.Strict);
            var cache = new Mock<IMemoryCache>(MockBehavior.Strict);

            var provider = DesktopProviderCatalog.CreateWeatherProvider(id, web.Object, settings.Object, cache.Object);

            provider.Id.Should().Be(expectedId);
            web.VerifyNoOtherCalls();
            settings.VerifyNoOtherCalls();
            cache.VerifyNoOtherCalls();
        }

        [Fact]
        public void CompositionRootRejectsUnknownProviderIdInsteadOfSilentlyChangingProvider()
        {
            var web = new Mock<IWebClient>();
            var settings = new Mock<IAppSettings>();
            var cache = new Mock<IMemoryCache>();

            Action act = () => DesktopProviderCatalog.CreateWeatherProvider("unknown", web.Object, settings.Object, cache.Object);

            act.Should().Throw<ArgumentException>().WithMessage("*Unknown weather provider*");
        }

        [Fact]
        public void RetiredMsnProviderIdMigratesToOpenMeteo()
        {
            var web = new Mock<IWebClient>(MockBehavior.Strict);
            var settings = new Mock<IAppSettings>(MockBehavior.Strict);
            var cache = new Mock<IMemoryCache>(MockBehavior.Strict);

            var provider = DesktopProviderCatalog.CreateWeatherProvider("msweather", web.Object, settings.Object, cache.Object);

            provider.Id.Should().Be("open-meteo");
            web.VerifyNoOtherCalls();
            settings.VerifyNoOtherCalls();
            cache.VerifyNoOtherCalls();
        }
    }
}
