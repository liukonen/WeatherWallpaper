using System;
using FluentAssertions;
using WeatherWallpaper.Contracts.Domain;
using WeatherWallpaper.Core.Services;
using Xunit;

namespace WeatherWallpaper.Tests.Core
{
    public class SolarCalculatorTests
    {
        [Fact]
        public void CalculatesDaylightWindowForSeattleSolstice()
        {
            var date = new DateTimeOffset(2026, 6, 21, 12, 0, 0, TimeSpan.FromHours(-7));
            var window = new SolarCalculator().GetSunWindow(new GeoPoint(47.6062, -122.3321), date);

            window.Sunrise.Should().BeBefore(date);
            window.Sunset.Should().BeAfter(date);
            window.IsDay(date).Should().BeTrue();
        }

        [Fact]
        public void PolarNightProducesNoDaylightForCurrentDate()
        {
            var date = new DateTimeOffset(2026, 12, 21, 12, 0, 0, TimeSpan.Zero);
            var window = new SolarCalculator().GetSunWindow(new GeoPoint(89, 0), date);

            window.IsDay(date).Should().BeFalse();
        }

        [Fact]
        public void SolarWindowForRemoteLocationDoesNotDependOnTheComputerOffset()
        {
            var location = new GeoPoint(35.6762, 139.6503);
            var instant = new DateTimeOffset(2026, 1, 1, 3, 0, 0, TimeSpan.Zero);
            var calculator = new SolarCalculator();

            var fromPacificComputer = calculator.GetSunWindow(location, instant.ToOffset(TimeSpan.FromHours(-8)));
            var fromAucklandComputer = calculator.GetSunWindow(location, instant.ToOffset(TimeSpan.FromHours(13)));

            fromPacificComputer.Sunrise.UtcDateTime.Should().Be(fromAucklandComputer.Sunrise.UtcDateTime);
            fromPacificComputer.Sunset.UtcDateTime.Should().Be(fromAucklandComputer.Sunset.UtcDateTime);
            fromPacificComputer.IsDay(instant).Should().Be(fromAucklandComputer.IsDay(instant));
        }
    }
}
