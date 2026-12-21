using System;
using System.Collections.Generic;
using System.Device.Location;
using System.Threading;
using WeatherDesktop.Domain.Contracts;

namespace WeatherDesktop.App.Services.Internal
{
    class SystemLatLong : ILatLongInterface
    {
        private readonly bool _DidItWork;
        KeyValuePair<double, double> _LatLong = new KeyValuePair<double, double>(0, 0);
        public SystemLatLong()
        {
            bool worked;
            _LatLong = GetLocationProperty(out worked);
            _DidItWork = worked;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Design", "CA1031:DoNotCatchGeneralExceptionTypes")]
        static KeyValuePair<double, double> GetLocationProperty(out bool worked)
        {
            worked = false;
            try
            {
                using (var locationFound = new ManualResetEventSlim(false))
                using (var watcher = new GeoCoordinateWatcher())
                {
                    GeoCoordinate changedLocation = null;
                    EventHandler<GeoPositionChangedEventArgs<GeoCoordinate>> positionChanged = (sender, args) =>
                    {
                        if (IsValid(args.Position.Location))
                        {
                            changedLocation = args.Position.Location;
                            locationFound.Set();
                        }
                    };
                    watcher.PositionChanged += positionChanged;

                    try
                    {
                        if (!watcher.TryStart(false, TimeSpan.FromMilliseconds(3000)))
                            return new KeyValuePair<double, double>();

                        var coord = watcher.Position.Location;
                        if (!IsValid(coord) && locationFound.Wait(TimeSpan.FromSeconds(8)))
                            coord = changedLocation;

                        if (!IsValid(coord))
                            return new KeyValuePair<double, double>();

                        worked = true;
                        return new KeyValuePair<double, double>(coord.Latitude, coord.Longitude);
                    }
                    finally
                    {
                        watcher.PositionChanged -= positionChanged;
                    }
                }
            }
            catch
            {
                // Location services can be unavailable or denied; startup falls back to user input.
                return new KeyValuePair<double, double>();
            }
        }

        private static bool IsValid(GeoCoordinate coordinate)
        {
            return coordinate != null && !coordinate.IsUnknown &&
                   !double.IsNaN(coordinate.Latitude) && !double.IsNaN(coordinate.Longitude) &&
                   !double.IsInfinity(coordinate.Latitude) && !double.IsInfinity(coordinate.Longitude) &&
                   coordinate.Latitude >= -90 && coordinate.Latitude <= 90 &&
                   coordinate.Longitude >= -180 && coordinate.Longitude <= 180;
        }

        public bool worked() => _DidItWork;
        public double Latitude() => _LatLong.Key; 
        public double Longitude() => _LatLong.Value; 

    }

}
