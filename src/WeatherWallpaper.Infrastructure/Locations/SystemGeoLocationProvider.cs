using System;
using System.Device.Location;
using System.Threading;
using WeatherWallpaper.Contracts.Abstractions;
using WeatherWallpaper.Contracts.Domain;

namespace WeatherWallpaper.Infrastructure.Locations
{
    public sealed class SystemGeoLocationProvider : ILocationProvider
    {
        public string Id => "system";

        public static GeoPoint? TryGetLocation()
        {
            try
            {
                using (var positionFound = new ManualResetEventSlim(false))
                using (var watcher = new GeoCoordinateWatcher())
                {
                    GeoCoordinate? changedLocation = null;
                    EventHandler<GeoPositionChangedEventArgs<GeoCoordinate>> positionChanged = (sender, args) =>
                    {
                        if (IsValid(args.Position.Location))
                        {
                            changedLocation = args.Position.Location;
                            positionFound.Set();
                        }
                    };
                    watcher.PositionChanged += positionChanged;
                    try
                    {
                        if (!watcher.TryStart(false, TimeSpan.FromSeconds(5))) return null;
                        var coordinate = watcher.Position.Location;
                        if (!IsValid(coordinate) && positionFound.Wait(TimeSpan.FromSeconds(8)))
                            coordinate = changedLocation!;
                        if (!IsValid(coordinate)) return null;
                        try { return new GeoPoint(coordinate.Latitude, coordinate.Longitude); }
                        catch (ArgumentOutOfRangeException) { return null; }
                    }
                    finally { watcher.PositionChanged -= positionChanged; }
                }
            }
            catch (Exception exception) when (exception is InvalidOperationException || exception is UnauthorizedAccessException || exception is System.Security.SecurityException)
            {
                return null;
            }
        }

        GeoPoint? ILocationProvider.TryGetLocation() => TryGetLocation();

        private static bool IsValid(GeoCoordinate? coordinate) => coordinate != null && !coordinate.IsUnknown &&
            !double.IsNaN(coordinate.Latitude) && !double.IsInfinity(coordinate.Latitude) &&
            !double.IsNaN(coordinate.Longitude) && !double.IsInfinity(coordinate.Longitude) &&
            coordinate.Latitude >= -90 && coordinate.Latitude <= 90 &&
            coordinate.Longitude >= -180 && coordinate.Longitude <= 180;
    }
}
