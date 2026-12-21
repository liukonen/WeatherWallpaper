using System;
using FluentAssertions;
using Moq;
using WeatherWallpaper.Contracts.Abstractions;
using WeatherWallpaper.Contracts.Domain;
using WeatherWallpaper.Core.Services;
using Xunit;

namespace WeatherWallpaper.Tests.Core
{
    public class LocationConsentServiceTests
    {
        [Fact]
        public void DeclinedIpConsentDoesNotCallIpProvider()
        {
            var settings = new Mock<IAppSettings>();
            settings.Setup(x => x.GetLocation()).Returns((GeoPoint?)null);
            var system = new Mock<ILocationProvider>();
            system.SetupGet(x => x.Id).Returns("system");
            system.Setup(x => x.TryGetLocation()).Returns((GeoPoint?)null);
            var ip = new Mock<ILocationProvider>();
            ip.SetupGet(x => x.Id).Returns("ip");
            var consent = new Mock<ILocationConsent>();
            consent.Setup(x => x.AllowApproximateIpLocation()).Returns(false);
            var service = new LocationConsentService(settings.Object, new[] { system.Object, ip.Object }, consent.Object);

            Action action = () => service.GetOrAcquireLocation();

            action.Should().Throw<InvalidOperationException>();
            ip.Verify(x => x.TryGetLocation(), Times.Never);
        }

        [Fact]
        public void SavesFirstSuccessfulProviderLocation()
        {
            var point = new GeoPoint(40.7, -74.0);
            var settings = new Mock<IAppSettings>();
            settings.Setup(x => x.GetLocation()).Returns((GeoPoint?)null);
            var system = new Mock<ILocationProvider>();
            system.SetupGet(x => x.Id).Returns("system");
            system.Setup(x => x.TryGetLocation()).Returns(point);
            var consent = new Mock<ILocationConsent>();
            var service = new LocationConsentService(settings.Object, new[] { system.Object }, consent.Object);

            service.GetOrAcquireLocation().Should().Be(point);

            settings.Verify(x => x.SetLocation(point), Times.Once);
            consent.Verify(x => x.AllowApproximateIpLocation(), Times.Never);
        }
    }
}
