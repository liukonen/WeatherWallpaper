using System;
using FluentAssertions;
using Moq;
using WeatherWallpaper.Contracts.Abstractions;
using WeatherWallpaper.Contracts.Domain;
using WeatherWallpaper.Infrastructure.Providers;
using Xunit;

namespace WeatherWallpaper.Tests.Infrastructure
{
    public class ProviderTests
    {
        [Fact]
        public void OpenMeteoProviderBuildsCoordinateUrlAndMapsResponse()
        {
            var web = new Mock<IWebClient>();
            var location = new GeoPoint(47.5, -122.3);
            web.Setup(client => client.Get(It.Is<Uri>(uri => uri.ToString().Contains("latitude=47.5") && uri.ToString().Contains("longitude=-122.3")),
                    It.IsAny<string>()))
                .Returns("{\"current\":{\"time\":\"2026-06-01T12:00\",\"temperature_2m\":12.5,\"weather_code\":2}}");

            var result = new OpenMeteoWeatherProvider(web.Object).GetCurrent(location, DateTimeOffset.UtcNow);

            result.Condition.Should().Be(WeatherCondition.PartlyCloudy);
            result.TemperatureCelsius.Should().Be(12.5);
            web.Verify(client => client.Get(It.IsAny<Uri>(), It.Is<string>(agent => agent.Contains("WeatherWallpaper"))), Times.Once);
        }

        [Fact]
        public void NoaaProviderUsesNonPersonalProjectUserAgentAndReturnedForecastUrl()
        {
            var web = new Mock<IWebClient>();
            web.SetupSequence(client => client.Get(It.IsAny<Uri>(), It.IsAny<string>()))
                .Returns("{\"properties\":{\"forecastHourly\":\"https://api.weather.gov/gridpoints/SEW/1,2/forecast/hourly\"}}")
                .Returns("{\"properties\":{\"periods\":[{\"startTime\":\"2026-06-01T12:00:00-07:00\",\"temperature\":68,\"temperatureUnit\":\"F\",\"shortForecast\":\"Rain showers\"}]}}");

            var result = new NoaaWeatherProvider(web.Object).GetCurrent(new GeoPoint(47.5, -122.3), DateTimeOffset.UtcNow);

            result.Condition.Should().Be(WeatherCondition.Rain);
            result.TemperatureCelsius.Should().BeApproximately(20, 0.01);
            NoaaWeatherProvider.ProjectUserAgent.Should().NotContain("@");
            web.Verify(client => client.Get(It.IsAny<Uri>(), NoaaWeatherProvider.ProjectUserAgent), Times.Exactly(2));
        }

        [Fact]
        public void OpenWeatherRequiresConfiguredKeyBeforeNetworkRequest()
        {
            var settings = new Mock<IAppSettings>();
            var web = new Mock<IWebClient>(MockBehavior.Strict);
            settings.Setup(x => x.Get("OpenWeather.ApiKey")).Returns((string?)null);

            Action act = () => new OpenWeatherProvider(web.Object, settings.Object)
                .GetCurrent(new GeoPoint(0, 0), DateTimeOffset.UtcNow);

            act.Should().Throw<InvalidOperationException>().WithMessage("*API key*");
            web.VerifyNoOtherCalls();
        }
    }
}
