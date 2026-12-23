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
        public void MapsFahrenheitPeriodToCelsiusAndUsesRequestTimeForSnapshotAge()
        {
            var start = DateTimeOffset.Parse("2026-06-01T12:00:00-07:00");
            var now = DateTimeOffset.Parse("2026-06-01T12:30:00-07:00");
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

            var snapshot = NoaaMapper.MapHourlyForecast(response, now);

            snapshot.Condition.Should().Be(WeatherCondition.Rain);
            snapshot.TemperatureCelsius.Should().BeApproximately(20, 0.001);
            snapshot.ObservedAt.Should().Be(now);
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

        [Fact]
        public void MapsTheHourlyPeriodValidNowInsteadOfAnUpcomingClearPeriod()
        {
            var now = DateTimeOffset.Parse("2026-06-01T12:30:00-07:00");
            var response = new NoaaForecastWireDto
            {
                Properties = new NoaaForecastPropertiesWireDto
                {
                    Periods = new[]
                    {
                        new NoaaForecastPeriodWireDto
                        {
                            StartTime = "2026-06-01T13:00:00-07:00", EndTime = "2026-06-01T14:00:00-07:00",
                            Temperature = 70, TemperatureUnit = "F", ShortForecast = "Clear"
                        },
                        new NoaaForecastPeriodWireDto
                        {
                            StartTime = "2026-06-01T12:00:00-07:00", EndTime = "2026-06-01T13:00:00-07:00",
                            Temperature = 65, TemperatureUnit = "F", ShortForecast = "Drizzle"
                        }
                    }
                }
            };

            var snapshot = NoaaMapper.MapHourlyForecast(response, now);

            snapshot.Condition.Should().Be(WeatherCondition.Drizzle);
            snapshot.Summary.Should().Be("Drizzle");
            snapshot.ObservedAt.Should().Be(now);
        }

        [Fact]
        public void MapsNwsDayAndNightPeriodsToDailyHighLowInLocationDate()
        {
            var response = new NoaaForecastWireDto
            {
                Properties = new NoaaForecastPropertiesWireDto
                {
                    Periods = new[]
                    {
                        new NoaaForecastPeriodWireDto
                        {
                            StartTime = "2026-06-01T06:00:00-07:00", IsDaytime = true,
                            Temperature = 80, TemperatureUnit = "F", ShortForecast = "Sunny"
                        },
                        new NoaaForecastPeriodWireDto
                        {
                            StartTime = "2026-06-01T18:00:00-07:00", IsDaytime = false,
                            Temperature = 55, TemperatureUnit = "F", ShortForecast = "Clear"
                        }
                    }
                }
            };

            var forecast = System.Linq.Enumerable.Single(NoaaMapper.MapDailyForecast(response));

            forecast.Date.Date.Should().Be(new DateTime(2026, 6, 1));
            forecast.Date.Offset.Should().Be(TimeSpan.FromHours(-7));
            forecast.HighCelsius.Should().BeApproximately((80 - 32) * 5.0 / 9.0, 0.001);
            forecast.LowCelsius.Should().BeApproximately((55 - 32) * 5.0 / 9.0, 0.001);
        }
    }
}
