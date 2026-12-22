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
        public void NoaaProviderUsesTheDailyForecastEndpointForForecastRows()
        {
            var web = new Mock<IWebClient>();
            web.SetupSequence(client => client.Get(It.IsAny<Uri>(), It.IsAny<string>()))
                .Returns("{\"properties\":{\"forecast\":\"https://api.weather.gov/gridpoints/SEW/1,2/forecast\"}}")
                .Returns("{\"properties\":{\"periods\":[{\"startTime\":\"2026-06-01T06:00:00-07:00\",\"isDaytime\":true,\"temperature\":80,\"temperatureUnit\":\"F\",\"shortForecast\":\"Sunny\"},{\"startTime\":\"2026-06-01T18:00:00-07:00\",\"isDaytime\":false,\"temperature\":55,\"temperatureUnit\":\"F\",\"shortForecast\":\"Clear\"}]}}");

            var forecast = System.Linq.Enumerable.Single(
                new NoaaWeatherProvider(web.Object).GetForecast(new GeoPoint(47.5, -122.3), DateTimeOffset.UtcNow));

            forecast.HighCelsius.Should().BeApproximately((80 - 32) * 5.0 / 9.0, 0.001);
            forecast.LowCelsius.Should().BeApproximately((55 - 32) * 5.0 / 9.0, 0.001);
            web.Verify(client => client.Get(It.Is<Uri>(uri => uri.AbsolutePath.EndsWith("/forecast", StringComparison.Ordinal)),
                NoaaWeatherProvider.ProjectUserAgent), Times.Once);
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

        [Fact]
        public void OpenMeteoProviderMapsDailyWeatherCodeAndLocationTimezoneOffset()
        {
            var web = new Mock<IWebClient>();
            web.Setup(client => client.Get(It.IsAny<Uri>(), It.IsAny<string>()))
                .Returns("{\"utc_offset_seconds\":-25200,\"daily\":{\"time\":[\"2026-06-01\"],\"temperature_2m_max\":[25],\"temperature_2m_min\":[12],\"weather_code\":[61]}}");

            var forecast = System.Linq.Enumerable.Single(
                new OpenMeteoWeatherProvider(web.Object).GetForecast(new GeoPoint(47.5, -122.3), DateTimeOffset.UtcNow));

            forecast.Condition.Should().Be(WeatherCondition.Rain);
            forecast.Date.Date.Should().Be(new DateTime(2026, 6, 1));
            forecast.Date.Offset.Should().Be(TimeSpan.FromHours(-7));
        }

        [Fact]
        public void OpenWeatherMapsForecastDaysUsingTheForecastLocationOffset()
        {
            var utc = new DateTimeOffset(2026, 6, 1, 2, 0, 0, TimeSpan.Zero);
            var response = new OpenWeatherForecastWireDto
            {
                City = new OpenWeatherCityWireDto { TimezoneOffsetSeconds = -7 * 60 * 60 },
                List = new[]
                {
                    new OpenWeatherForecastItemWireDto
                    {
                        UnixDt = utc.ToUnixTimeSeconds(),
                        Main = new OpenWeatherForecastMainWireDto { TempMax = 22, TempMin = 12 },
                        Weather = new[] { new OpenWeatherConditionWireDto { Id = 500 } }
                    }
                }
            };

            var forecast = System.Linq.Enumerable.Single(OpenWeatherMapper.MapForecast(response, utc));

            forecast.Date.Date.Should().Be(new DateTime(2026, 5, 31));
            forecast.Date.Offset.Should().Be(TimeSpan.FromHours(-7));
        }
    }
}
