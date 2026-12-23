using System;

namespace WeatherWallpaper.Contracts.Domain
{
    public readonly struct GeoPoint : IEquatable<GeoPoint>
    {
        public GeoPoint(double latitude, double longitude)
        {
            if (double.IsNaN(latitude) || double.IsInfinity(latitude) || latitude < -90 || latitude > 90)
                throw new ArgumentOutOfRangeException(nameof(latitude));
            if (double.IsNaN(longitude) || double.IsInfinity(longitude) || longitude < -180 || longitude > 180)
                throw new ArgumentOutOfRangeException(nameof(longitude));

            Latitude = latitude;
            Longitude = longitude;
        }

        public double Latitude { get; }
        public double Longitude { get; }

        public bool Equals(GeoPoint other) => Latitude.CompareTo(other.Latitude) == 0 && Longitude.CompareTo(other.Longitude) == 0;
        public override bool Equals(object? obj) => obj is GeoPoint other && Equals(other);
        public override int GetHashCode() => (Latitude.GetHashCode() * 397) ^ Longitude.GetHashCode();
        public override string ToString() => string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:R},{1:R}", Latitude, Longitude);
    }
}
