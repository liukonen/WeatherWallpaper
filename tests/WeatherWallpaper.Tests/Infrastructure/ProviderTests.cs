using System;
using System.Linq;
using FluentAssertions;
using Moq;
using WeatherWallpaper.Contracts.Abstractions;
using WeatherWallpaper.Contracts.Domain;
using WeatherWallpaper.Infrastructure.Providers;
using WeatherWallpaper.Infrastructure.Services;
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

            var provider = new NoaaWeatherProvider(web.Object);
            var result = provider.GetCurrent(new GeoPoint(47.5, -122.3), DateTimeOffset.UtcNow);

            result.Condition.Should().Be(WeatherCondition.Rain);
            result.TemperatureCelsius.Should().BeApproximately(20, 0.01);
            provider.LastCacheLifetime.Should().Be(TimeSpan.FromMinutes(30));
            NoaaWeatherProvider.ProjectUserAgent.Should().NotContain("@");
            web.Verify(client => client.Get(It.IsAny<Uri>(), NoaaWeatherProvider.ProjectUserAgent), Times.Exactly(2));
        }

        [Fact]
        public void NoaaProviderUsesTheShortestResponseCacheHeader()
        {
            var web = new Mock<IHttpResponseMetadataClient>(MockBehavior.Strict);
            web.SetupSequence(client => client.GetWithMetadata(It.IsAny<Uri>(), NoaaWeatherProvider.ProjectUserAgent))
                .Returns(new HttpResponseData(
                    "{\"properties\":{\"forecastHourly\":\"https://api.weather.gov/gridpoints/SEW/1,2/forecast/hourly\"}}",
                    TimeSpan.FromHours(2)))
                .Returns(new HttpResponseData(
                    "{\"properties\":{\"periods\":[{\"startTime\":\"2026-06-01T12:00:00-07:00\",\"endTime\":\"2026-06-01T18:00:00-07:00\",\"temperature\":68,\"temperatureUnit\":\"F\",\"shortForecast\":\"Rain\"}]}}",
                    TimeSpan.FromMinutes(15)));
            var provider = new NoaaWeatherProvider(web.Object);

            provider.GetCurrent(new GeoPoint(47.5, -122.3), DateTimeOffset.UtcNow);

            provider.LastCacheLifetime.Should().Be(TimeSpan.FromMinutes(15));
        }

        [Fact]
        public void NoaaProviderCapsResponseCacheHeadersAtOneHour()
        {
            var web = new Mock<IHttpResponseMetadataClient>(MockBehavior.Strict);
            web.SetupSequence(client => client.GetWithMetadata(It.IsAny<Uri>(), NoaaWeatherProvider.ProjectUserAgent))
                .Returns(new HttpResponseData(
                    "{\"properties\":{\"forecast\":\"https://api.weather.gov/gridpoints/SEW/1,2/forecast\"}}",
                    TimeSpan.FromHours(2)))
                .Returns(new HttpResponseData(
                    "{\"properties\":{\"periods\":[{\"startTime\":\"2026-06-01T06:00:00-07:00\",\"isDaytime\":true,\"temperature\":80,\"temperatureUnit\":\"F\",\"shortForecast\":\"Sunny\"}]}}",
                    TimeSpan.FromHours(2)));
            var provider = new NoaaWeatherProvider(web.Object);

            provider.GetForecast(new GeoPoint(47.5, -122.3), DateTimeOffset.UtcNow).Should().HaveCount(1);

            provider.LastCacheLifetime.Should().Be(TimeSpan.FromHours(1));
        }

        [Fact]
        public void NoaaProviderUsesTheDailyForecastEndpointForForecastRows()
        {
            var web = new Mock<IWebClient>();
            web.SetupSequence(client => client.Get(It.IsAny<Uri>(), It.IsAny<string>()))
                .Returns("{\"properties\":{\"forecast\":\"https://api.weather.gov/gridpoints/SEW/1,2/forecast\"}}")
                .Returns("{\"properties\":{\"periods\":[{\"startTime\":\"2026-06-01T06:00:00-07:00\",\"isDaytime\":true,\"temperature\":80,\"temperatureUnit\":\"F\",\"shortForecast\":\"Sunny\"},{\"startTime\":\"2026-06-01T18:00:00-07:00\",\"isDaytime\":false,\"temperature\":55,\"temperatureUnit\":\"F\",\"shortForecast\":\"Clear\"},{\"startTime\":\"2026-06-02T06:00:00-07:00\",\"isDaytime\":true,\"temperature\":82,\"temperatureUnit\":\"F\",\"shortForecast\":\"Cloudy\"},{\"startTime\":\"2026-06-02T18:00:00-07:00\",\"isDaytime\":false,\"temperature\":57,\"temperatureUnit\":\"F\",\"shortForecast\":\"Clear\"},{\"startTime\":\"2026-06-03T06:00:00-07:00\",\"isDaytime\":true,\"temperature\":83,\"temperatureUnit\":\"F\",\"shortForecast\":\"Rain\"},{\"startTime\":\"2026-06-03T18:00:00-07:00\",\"isDaytime\":false,\"temperature\":56,\"temperatureUnit\":\"F\",\"shortForecast\":\"Cloudy\"},{\"startTime\":\"2026-06-04T06:00:00-07:00\",\"isDaytime\":true,\"temperature\":84,\"temperatureUnit\":\"F\",\"shortForecast\":\"Sunny\"},{\"startTime\":\"2026-06-04T18:00:00-07:00\",\"isDaytime\":false,\"temperature\":58,\"temperatureUnit\":\"F\",\"shortForecast\":\"Clear\"}]}}");

            var forecast = System.Linq.Enumerable.ToList(
                new NoaaWeatherProvider(web.Object).GetForecast(new GeoPoint(47.5, -122.3), DateTimeOffset.UtcNow));

            forecast.Should().HaveCount(3);
            forecast[0].HighCelsius.Should().BeApproximately((80 - 32) * 5.0 / 9.0, 0.001);
            forecast[0].LowCelsius.Should().BeApproximately((55 - 32) * 5.0 / 9.0, 0.001);
            forecast[1].Condition.Should().Be(WeatherCondition.Cloudy);
            forecast[2].Condition.Should().Be(WeatherCondition.Rain);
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
                .Returns("{\"utc_offset_seconds\":-25200,\"daily\":{\"time\":[\"2026-06-01\",\"2026-06-02\",\"2026-06-03\",\"2026-06-04\"],\"temperature_2m_max\":[25,26,27,28],\"temperature_2m_min\":[12,13,14,15],\"weather_code\":[61,2,3,0]}}");

            var forecast = System.Linq.Enumerable.ToList(
                new OpenMeteoWeatherProvider(web.Object).GetForecast(new GeoPoint(47.5, -122.3), DateTimeOffset.UtcNow));

            forecast.Should().HaveCount(3);
            forecast[0].Condition.Should().Be(WeatherCondition.Rain);
            forecast[0].Date.Date.Should().Be(new DateTime(2026, 6, 1));
            forecast[0].Date.Offset.Should().Be(TimeSpan.FromHours(-7));
            web.Verify(client => client.Get(It.Is<Uri>(uri => uri.Query.Contains("forecast_days=3")), It.IsAny<string>()), Times.Once);
        }

        [Fact]
        public void OpenWeatherMapsOnlyTheFirstThreeForecastDays()
        {
            var offset = TimeSpan.FromHours(-7);
            var start = new DateTimeOffset(2026, 6, 1, 12, 0, 0, offset);
            var response = new OpenWeatherForecastWireDto
            {
                City = new OpenWeatherCityWireDto { TimezoneOffsetSeconds = (int)offset.TotalSeconds },
                List = System.Linq.Enumerable.Range(0, 4).Select(day => new OpenWeatherForecastItemWireDto
                {
                    UnixDt = start.AddDays(day).ToUnixTimeSeconds(),
                    Main = new OpenWeatherForecastMainWireDto { TempMax = 20 + day, TempMin = 10 + day },
                    Weather = new[] { new OpenWeatherConditionWireDto { Id = 800 } }
                }).ToArray()
            };

            var forecast = System.Linq.Enumerable.ToList(OpenWeatherMapper.MapForecast(response, start));

            forecast.Should().HaveCount(3);
            forecast[0].HighCelsius.Should().Be(20);
            forecast[2].Date.Date.Should().Be(new DateTime(2026, 6, 3));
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
