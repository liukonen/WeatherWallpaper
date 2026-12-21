using System.Collections.Generic;
using WeatherDesktop.App.Services.External.Gov3;
using WeatherDesktop.App.Services.External.OpenWeather;
using WeatherDesktop.App.Services.External.SunRiseSet;
using WeatherDesktop.App.Services.Internal;
using WeatherDesktop.App.Services.Mocks;
using WeatherDesktop.Domain.Contracts;
using WeatherDesktop.Infrastructure.Data;

namespace WeatherDesktop.App
{
    /// <summary>
    /// The authoritative list of providers shipped in this executable. Add new built-in
    /// implementations here; providers are not discovered by scanning assemblies.
    /// </summary>
    internal static class BuiltInProviders
    {
        internal const string DefaultWeather = "GovWeather3";
        internal const string DefaultSunriseSunset = "InternalSunRiseSet";

        // MSWeather is intentionally not registered: it calls Microsoft's retired MSN Weather API.
        internal static readonly IReadOnlyList<ProviderRegistration<ISharedWeatherinterface>> Weather =
            new ProviderRegistration<ISharedWeatherinterface>[]
            {
                new ProviderRegistration<ISharedWeatherinterface>("GovWeather3", typeof(GovWeather3), () => new GovWeather3()),
                new ProviderRegistration<ISharedWeatherinterface>("OpenWeatherMap", typeof(OpenWeatherMap), () => new OpenWeatherMap()),
                new ProviderRegistration<ISharedWeatherinterface>("Mock_Weather", typeof(Mock_Weather), () => new Mock_Weather())
            };

        internal static readonly IReadOnlyList<ProviderRegistration<ISunRiseSetInterface>> SunriseSunset =
            new ProviderRegistration<ISunRiseSetInterface>[]
            {
                new ProviderRegistration<ISunRiseSetInterface>("InternalSunRiseSet", typeof(InternalSunRiseSet), () => new InternalSunRiseSet()),
                new ProviderRegistration<ISunRiseSetInterface>("ExternalSunRiseSet", typeof(SunRiseSet), () => new SunRiseSet()),
                new ProviderRegistration<ISunRiseSetInterface>("OpenWeatherAPISRS", typeof(OpenWeatherAPISRS), () => new OpenWeatherAPISRS()),
                new ProviderRegistration<ISunRiseSetInterface>("Mock_SunRiseSet", typeof(Mock_SunRiseSet), () => new Mock_SunRiseSet())
            };

        internal static readonly IReadOnlyList<ProviderRegistration<ILatLongInterface>> Locations =
            new ProviderRegistration<ILatLongInterface>[]
            {
                new ProviderRegistration<ILatLongInterface>("SystemLatLong", typeof(SystemLatLong), () => new SystemLatLong()),
                new ProviderRegistration<ILatLongInterface>("OpenWeatherLatLong", typeof(OpenWeatherLatLong), () => new OpenWeatherLatLong()),
                new ProviderRegistration<ILatLongInterface>("OpenDataFlatFileLookup", typeof(OpenDataFlatFileLookup), () => new OpenDataFlatFileLookup())
            };

    }
}
