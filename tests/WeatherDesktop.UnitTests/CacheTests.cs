using System;
using WeatherDesktop.Domain.Shared;
using Xunit;

namespace WeatherDesktop.UnitTests
{
    public class CacheTests
    {
        [Fact]
        public void MemCacheHandler_IsSingletonAndStoresItems()
        {
            var key = "WeatherDesktop.UnitTests." + Guid.NewGuid().ToString("N");
            var first = MemCacheHandler.Instance;
            var second = MemCacheHandler.Instance;

            first.SetItem(key, "cached", 5);

            Assert.Same(first, second);
            Assert.True(first.Exists(key));
            Assert.Equal("cached", first.GetItem<string>(key));
        }

        [Fact]
        public void MemCacheHandler_ReturnsNoValueForMissingKey()
        {
            var key = "WeatherDesktop.UnitTests.Missing." + Guid.NewGuid().ToString("N");

            Assert.False(MemCacheHandler.Instance.Exists(key));
            Assert.Null(MemCacheHandler.Instance.GetItem<string>(key));
        }
    }
}
