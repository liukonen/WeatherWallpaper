using System;
using FluentAssertions;
using WeatherWallpaper.Contracts.Domain;
using WeatherWallpaper.Infrastructure.Providers;
using Xunit;

namespace WeatherWallpaper.Tests.Infrastructure
{
    public class NoaaMapperTests
    {
        [Fact]
        public void UsesPointResponseForecastUrlAndRejectsInsecureUrls()
        {
            NoaaMapper.GetHourlyForecastUri(new NoaaPointsWireDto
            {
                Properties = new NoaaPointsPropertiesWireDto { ForecastHourly = "https://api.weather.gov/gridpoints/SEW/1,2/forecast/hourly" }
            }).Host.Should().Be("api.weather.gov");

            Action invalid = () => NoaaMapper.GetHourlyForecastUri(new NoaaPointsWireDto
            {
                Properties = new NoaaPointsPropertiesWireDto { ForecastHourly = "http://example.test/forecast" }
            });
            invalid.Should().Throw<FormatException>();
        }

        [Fact]
        public void MapsFahrenheitPeriodToCelsiusAndLocalTimestamp()
        {
            var start = DateTimeOffset.Parse("2026-06-01T12:00:00-07:00");
            var response = new NoaaForecastWireDto
            {
                Properties = new NoaaForecastPropertiesWireDto
                {
                    Periods = new[]
                    {
                        new NoaaForecastPeriodWireDto
                        {
                            StartTime = start.ToString("o"), Temperature = 68, TemperatureUnit = "F", ShortForecast = "Rain showers"
                        }
                    }
                }
            };

            var snapshot = NoaaMapper.MapHourlyForecast(response, DateTimeOffset.UtcNow);

            snapshot.Condition.Should().Be(WeatherCondition.Rain);
            snapshot.TemperatureCelsius.Should().BeApproximately(20, 0.001);
            snapshot.ObservedAt.Should().Be(start);
        }

        [Fact]
        public void RejectsForecastWithoutPeriods()
        {
            Action act = () => NoaaMapper.MapHourlyForecast(new NoaaForecastWireDto
            {
                Properties = new NoaaForecastPropertiesWireDto { Periods = Array.Empty<NoaaForecastPeriodWireDto>() }
            }, DateTimeOffset.UtcNow);

            act.Should().Throw<FormatException>();
        }
    }
}
