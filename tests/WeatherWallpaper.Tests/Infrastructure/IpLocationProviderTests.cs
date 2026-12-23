using System;
using System.Collections.Generic;
using FluentAssertions;
using Moq;
using WeatherWallpaper.Contracts.Abstractions;
using WeatherWallpaper.Contracts.Domain;
using WeatherWallpaper.Infrastructure.Locations;
using Xunit;

namespace WeatherWallpaper.Tests.Infrastructure
{
    public class IpLocationProviderTests
    {
        private static readonly Mock<IAppSettings> mockSettings = new Mock<IAppSettings>();

        [Fact]
        public void TryGetLocation_ReturnsGeoPointAndStoresCity_WhenResponseIsSuccessful()
        {
            var web = new Mock<IWebClient>(MockBehavior.Strict);
            web.Setup(client => client.Get(It.IsAny<Uri>(), It.IsAny<string>()))
                .Returns(@"{""latitude"": 37.7749, ""longitude"": -122.4194, ""city"": ""San Francisco""}");

            var provider = new IpLocationProvider(web.Object, mockSettings.Object);
            var result = provider.TryGetLocation();

            result.Should().NotBeNull();
            result.Value.Latitude.Should().Be(37.7749);
            result.Value.Longitude.Should().Be(-122.4194);
            mockSettings.Verify(settings => settings.Set("Location.IpCity", "San Francisco"), Times.Once);
        }

        [Fact]
        public void TryGetLocation_ReturnsNull_WhenResponseHasErrorBooleanTrue()
        {
            var web = new Mock<IWebClient>(MockBehavior.Strict);
            web.Setup(client => client.Get(It.IsAny<Uri>(), It.IsAny<string>()))
                .Returns(@"{""error"": true}");

            var provider = new IpLocationProvider(web.Object, mockSettings.Object);
            var result = provider.TryGetLocation();

            result.Should().BeNull();
        }

        [Fact]
        public void TryGetLocation_ReturnsNull_WhenResponseHasNumericErrorZero()
        {
            var web = new Mock<IWebClient>(MockBehavior.Strict);
            web.Setup(client => client.Get(It.IsAny<Uri>(), It.IsAny<string>()))
                .Returns(@"{""error"": 0}");

            var provider = new IpLocationProvider(web.Object, mockSettings.Object);
            var result = provider.TryGetLocation();

            result.Should().BeNull();
        }

        [Fact]
        public void TryGetLocation_ReturnsNull_WhenResponseHasErrorString()
        {
            var web = new Mock<IWebClient>(MockBehavior.Strict);
            web.Setup(client => client.Get(It.IsAny<Uri>(), It.IsAny<string>()))
                .Returns(@"{""error"": ""some error""}");

            var provider = new IpLocationProvider(web.Object, mockSettings.Object);
            var result = provider.TryGetLocation();

            result.Should().BeNull();
        }

        [Fact]
        public void TryGetLocation_ReturnsNull_WhenCityIsMissing()
        {
            var web = new Mock<IWebClient>(MockBehavior.Strict);
            web.Setup(client => client.Get(It.IsAny<Uri>(), It.IsAny<string>()))
                .Returns(@"{""latitude"": 37.7749, ""longitude"": -122.4194}");

            var provider = new IpLocationProvider(web.Object, mockSettings.Object);
            var result = provider.TryGetLocation();

            result.Should().BeNull();
        }
    }
}
