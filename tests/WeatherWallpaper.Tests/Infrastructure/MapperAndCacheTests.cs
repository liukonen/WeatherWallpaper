using System;
using FluentAssertions;
using Moq;
using WeatherWallpaper.Contracts.Abstractions;
using WeatherWallpaper.Contracts.Domain;
using WeatherWallpaper.Core.Services;
using WeatherWallpaper.Infrastructure.Providers;
using Xunit;

namespace WeatherWallpaper.Tests.Infrastructure
{
    public class MapperAndCacheTests
    {
        [Theory]
        [InlineData("Clear skies", WeatherCondition.Clear)]
        [InlineData("Partly cloudy", WeatherCondition.PartlyCloudy)]
        [InlineData("Overcast", WeatherCondition.Cloudy)]
        [InlineData("Mist and fog", WeatherCondition.Fog)]
        [InlineData("Light drizzle", WeatherCondition.Drizzle)]
        [InlineData("Rain showers", WeatherCondition.Rain)]
        [InlineData("Heavy snow", WeatherCondition.Snow)]
        [InlineData("Thunderstorm", WeatherCondition.Thunderstorm)]
        [InlineData("unmapped condition", WeatherCondition.Unknown)]
        [InlineData(null, WeatherCondition.Unknown)]
        public void DescriptionMapperClassifiesProviderText(string? description, WeatherCondition expected)
        {
            WeatherDescriptionMapper.Map(description).Should().Be(expected);
        }

        [Theory]
        [InlineData(200, WeatherCondition.Thunderstorm)]
        [InlineData(321, WeatherCondition.Drizzle)]
        [InlineData(531, WeatherCondition.Rain)]
        [InlineData(622, WeatherCondition.Snow)]
        [InlineData(741, WeatherCondition.Fog)]
        [InlineData(800, WeatherCondition.Clear)]
        [InlineData(801, WeatherCondition.PartlyCloudy)]
        [InlineData(804, WeatherCondition.Cloudy)]
        [InlineData(999, WeatherCondition.Unknown)]
        public void OpenWeatherCodeMapperClassifiesNumericConditions(int code, WeatherCondition expected)
        {
            OpenWeatherMapper.MapCondition(code).Should().Be(expected);
        }

        [Fact]
        public void CachingWeatherProviderCachesThenRefreshesExpiredSnapshots()
        {
            var now = DateTimeOffset.UtcNow;
            var point = new GeoPoint(10, 20);
            var first = new WeatherSnapshot(WeatherCondition.Clear, now, 15);
            var second = new WeatherSnapshot(WeatherCondition.Rain, now.AddMinutes(20), 12);
            var inner = new Mock<IWeatherProvider>();
            inner.SetupGet(x => x.Id).Returns("weather-test");
            inner.SetupGet(x => x.DisplayName).Returns("Test provider");
            inner.Setup(x => x.GetCurrent(point, It.IsAny<DateTimeOffset>())).Returns(second);
            var cache = new Mock<IMemoryCache>();
            WeatherSnapshot? cached = first;
            cache.Setup(x => x.TryGet<WeatherSnapshot>(It.IsAny<string>(), out cached)).Returns(true);
            var provider = new CachingWeatherProvider(inner.Object, cache.Object, TimeSpan.FromMinutes(10));

            provider.GetCurrent(point, now).Should().Be(first);
            provider.GetCurrent(point, now.AddMinutes(11)).Should().Be(second);
            inner.Verify(x => x.GetCurrent(point, It.IsAny<DateTimeOffset>()), Times.Once);
            cache.Verify(x => x.Set(It.IsAny<string>(), second, TimeSpan.FromMinutes(10)), Times.Once);
        }
    }
}
