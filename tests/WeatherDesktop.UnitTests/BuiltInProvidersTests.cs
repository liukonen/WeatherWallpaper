using System.Linq;
using WeatherDesktop.App;
using WeatherDesktop.Domain.Contracts;
using Xunit;

namespace WeatherDesktop.UnitTests
{
    public class BuiltInProvidersTests
    {
        [Fact]
        public void RegistryListsBuiltInProvidersExplicitly()
        {
            Assert.Equal(new[] { "GovWeather3", "OpenWeatherMap", "Mock_Weather" },
                BuiltInProviders.Weather.Select(provider => provider.Name));
            Assert.Equal(new[] { "InternalSunRiseSet", "ExternalSunRiseSet", "OpenWeatherAPISRS", "Mock_SunRiseSet" },
                BuiltInProviders.SunriseSunset.Select(provider => provider.Name));
            Assert.Equal(new[] { "SystemLatLong", "OpenWeatherLatLong", "OpenDataFlatFileLookup" },
                BuiltInProviders.Locations.Select(provider => provider.Name));
        }

        [Fact]
        public void RegistryUsesTheIntendedDefaultProviders()
        {
            Assert.Equal("GovWeather3", BuiltInProviders.DefaultWeather);
            Assert.Equal("InternalSunRiseSet", BuiltInProviders.DefaultSunriseSunset);
        }

        [Fact]
        public void RegistrationsCreateProviderInstancesOnDemand()
        {
            var first = BuiltInProviders.SunriseSunset
                .Single(provider => provider.Name == BuiltInProviders.DefaultSunriseSunset).Create();
            var second = BuiltInProviders.SunriseSunset
                .Single(provider => provider.Name == BuiltInProviders.DefaultSunriseSunset).Create();

            Assert.IsAssignableFrom<ISunRiseSetInterface>(first);
            Assert.NotSame(first, second);
        }
    }
}
