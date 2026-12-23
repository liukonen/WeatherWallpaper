using System;
using System.Collections.Generic;
using System.Linq;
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
        [InlineData("Cloudy", WeatherCondition.Cloudy)]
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
        public void CachingWeatherProviderCachesCurrentAndForecastForThirtyMinutesUntilInvalidated()
        {
            var now = DateTimeOffset.UtcNow;
            var point = new GeoPoint(10, 20);
            var first = new WeatherSnapshot(WeatherCondition.Clear, now, 15);
            var second = new WeatherSnapshot(WeatherCondition.Rain, now.AddMinutes(31), 12);
            var firstForecast = new[] { new WeatherForecast(now, WeatherCondition.Clear, 20, 10, "Clear") };
            var secondForecast = new[] { new WeatherForecast(now.AddDays(1), WeatherCondition.Rain, 18, 9, "Rain") };
            var inner = new Mock<IWeatherProvider>();
            inner.SetupGet(x => x.Id).Returns("weather-test");
            inner.SetupGet(x => x.DisplayName).Returns("Test provider");
            inner.SetupSequence(x => x.GetCurrent(point, It.IsAny<DateTimeOffset>())).Returns(first).Returns(second);
            inner.SetupSequence(x => x.GetForecast(point, It.IsAny<DateTimeOffset>()))
                .Returns(firstForecast).Returns(secondForecast);
            var cache = new TestMemoryCache();
            var provider = new CachingWeatherProvider(inner.Object, cache);

            provider.GetCurrent(point, now).Should().Be(first);
            provider.GetForecast(point, now).Single().Summary.Should().Be("Clear");

            provider.GetCurrent(point, now.AddMinutes(15)).Should().Be(first);
            provider.GetForecast(point, now.AddMinutes(15)).Single().Summary.Should().Be("Clear");
            cache.Lifetimes.Should().HaveCount(2).And.OnlyContain(lifetime => lifetime == TimeSpan.FromMinutes(30));

            provider.Invalidate(point);

            provider.GetCurrent(point, now.AddMinutes(16)).Should().Be(second);
            provider.GetForecast(point, now.AddMinutes(16)).Single().Summary.Should().Be("Rain");
            inner.Verify(x => x.GetCurrent(point, It.IsAny<DateTimeOffset>()), Times.Exactly(2));
            inner.Verify(x => x.GetForecast(point, It.IsAny<DateTimeOffset>()), Times.Exactly(2));
        }

        private sealed class TestMemoryCache : IMemoryCache
        {
            private readonly Dictionary<string, object> _values = new Dictionary<string, object>();
            private readonly Dictionary<string, TimeSpan> _lifetimes = new Dictionary<string, TimeSpan>();

            public IEnumerable<TimeSpan> Lifetimes => _lifetimes.Values;

            public bool TryGet<T>(string key, out T? value)
            {
                if (_values.TryGetValue(key, out var item) && item is T typed)
                {
                    value = typed;
                    return true;
                }

                value = default;
                return false;
            }

            public void Set<T>(string key, T value, TimeSpan lifetime)
            {
                _values[key] = value!;
                _lifetimes[key] = lifetime;
            }

            public void Remove(string key)
            {
                _values.Remove(key);
                _lifetimes.Remove(key);
            }
        }
    }
}
