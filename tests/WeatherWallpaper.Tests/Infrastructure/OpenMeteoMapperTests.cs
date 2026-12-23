using System;
using FluentAssertions;
using WeatherWallpaper.Contracts.Domain;
using WeatherWallpaper.Infrastructure.Providers;
using Xunit;

namespace WeatherWallpaper.Tests.Infrastructure
{
    public class OpenMeteoMapperTests
    {
        [Theory]
        [InlineData(0, WeatherCondition.Clear)]
        [InlineData(2, WeatherCondition.PartlyCloudy)]
        [InlineData(3, WeatherCondition.Cloudy)]
        [InlineData(45, WeatherCondition.Fog)]
        [InlineData(51, WeatherCondition.Drizzle)]
        [InlineData(61, WeatherCondition.Rain)]
        [InlineData(71, WeatherCondition.Snow)]
        [InlineData(95, WeatherCondition.Thunderstorm)]
        [InlineData(999, WeatherCondition.Unknown)]
        public void MapsWmoCode(int code, WeatherCondition expected)
        {
            OpenMeteoMapper.MapCondition(code).Should().Be(expected);
        }

        [Fact]
        public void MapsTypedCurrentPayloadAndUsesFallbackTimestampWhenMissing()
        {
            var now = new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);
            var snapshot = OpenMeteoMapper.Map(new OpenMeteoWireDto
            {
                Current = new OpenMeteoCurrentWireDto { WeatherCode = 63, TemperatureCelsius = 14.5 }
            }, now);

            snapshot.Condition.Should().Be(WeatherCondition.Rain);
            snapshot.TemperatureCelsius.Should().Be(14.5);
            snapshot.ObservedAt.Should().Be(now);
        }

        [Theory]
        [InlineData(0, "Clear sky")]
        [InlineData(1, "Mainly clear")]
        [InlineData(2, "Partly cloudy")]
        [InlineData(3, "Overcast")]
        [InlineData(45, "Fog")]
        [InlineData(48, "Fog")]
        [InlineData(51, "Drizzle")]
        [InlineData(53, "Drizzle")]
        [InlineData(55, "Drizzle")]
        [InlineData(56, "Drizzle")]
        [InlineData(57, "Drizzle")]
        [InlineData(61, "Rain")]
        [InlineData(63, "Rain")]
        [InlineData(65, "Rain")]
        [InlineData(66, "Rain")]
        [InlineData(67, "Rain")]
        [InlineData(80, "Rain")]
        [InlineData(81, "Rain")]
        [InlineData(82, "Rain")]
        [InlineData(71, "Snow")]
        [InlineData(73, "Snow")]
        [InlineData(75, "Snow")]
        [InlineData(77, "Snow")]
        [InlineData(85, "Snow")]
        [InlineData(86, "Snow")]
        [InlineData(95, "Thunderstorm")]
        [InlineData(96, "Thunderstorm")]
        [InlineData(97, "Thunderstorm")]
        [InlineData(99, "Thunderstorm")]
        [InlineData(999, "Unknown weather")]
        public void MapsWmoCodeToDescription(int code, string description)
        {
            var snapshot = OpenMeteoMapper.Map(new OpenMeteoWireDto
            {
                Current = new OpenMeteoCurrentWireDto { WeatherCode = code }
            }, DateTimeOffset.UtcNow);

            snapshot.Summary.Should().Be(description);
        }

        [Fact]
        public void RejectsMissingCurrentConditions()
        {
            Action act = () => OpenMeteoMapper.Map(new OpenMeteoWireDto(), DateTimeOffset.UtcNow);
            act.Should().Throw<FormatException>();
        }

        [Fact]
        public void KeepsOpenMeteoLocalTimeAndDateAtTheProvidersUtcOffset()
        {
            var response = new OpenMeteoWireDto
            {
                UtcOffsetSeconds = -7 * 60 * 60,
                Current = new OpenMeteoCurrentWireDto
                {
                    Time = "2026-06-01T12:30",
                    WeatherCode = 1
                },
                Daily = new OpenMeteoDailyWireDto
                {
                    Time = new[] { "2026-06-01" },
                    Temperature2mMax = new[] { 20.0 },
                    Temperature2mMin = new[] { 10.0 },
                    Weathercode = new[] { 2 }
                }
            };

            var snapshot = OpenMeteoMapper.Map(response, DateTimeOffset.UtcNow);
            var forecast = System.Linq.Enumerable.Single(OpenMeteoMapper.MapForecast(response, DateTimeOffset.UtcNow));

            snapshot.ObservedAt.Hour.Should().Be(12);
            snapshot.ObservedAt.Offset.Should().Be(TimeSpan.FromHours(-7));
            forecast.Date.Date.Should().Be(new DateTime(2026, 6, 1));
            forecast.Date.Offset.Should().Be(TimeSpan.FromHours(-7));
        }
    }
}
