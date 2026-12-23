using System;
using System.Collections.Generic;
using System.Linq;
using WeatherWallpaper.Contracts.Abstractions;
using WeatherWallpaper.Contracts.Domain;

namespace WeatherWallpaper.Core.Services
{
    public interface ILocationConsentService
    {
        GeoPoint GetOrAcquireLocation();
    }

    public sealed class LocationConsentService : ILocationConsentService
    {
        private readonly IAppSettings _settings;
        private readonly IReadOnlyList<ILocationProvider> _providers;
        private readonly ILocationConsent _consent;

        public LocationConsentService(IAppSettings settings, IEnumerable<ILocationProvider> providers, ILocationConsent consent)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _providers = (providers ?? throw new ArgumentNullException(nameof(providers))).ToArray();
            _consent = consent ?? throw new ArgumentNullException(nameof(consent));
        }

        public GeoPoint GetOrAcquireLocation()
        {
            var saved = _settings.GetLocation();
            if (saved.HasValue) return saved.Value;

            foreach (var provider in _providers)
            {
                if (string.Equals(provider.Id, "ip", StringComparison.OrdinalIgnoreCase) && !_consent.AllowApproximateIpLocation())
                    continue;
                var location = provider.TryGetLocation();
                if (!location.HasValue) continue;
                _settings.SetLocation(location.Value);
                return location.Value;
            }

            throw new InvalidOperationException("No location is configured and no location provider returned coordinates.");
        }
    }
}
