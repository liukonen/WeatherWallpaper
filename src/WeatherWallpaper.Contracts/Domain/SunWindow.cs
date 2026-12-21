using System;

namespace WeatherWallpaper.Contracts.Domain
{
    public sealed class SunWindow
    {
        public SunWindow(DateTimeOffset sunrise, DateTimeOffset sunset)
        {
            if (sunset <= sunrise) throw new ArgumentException("Sunset must be later than sunrise.", nameof(sunset));
            Sunrise = sunrise;
            Sunset = sunset;
        }

        public DateTimeOffset Sunrise { get; }
        public DateTimeOffset Sunset { get; }

        public bool IsDay(DateTimeOffset instant) => instant >= Sunrise && instant < Sunset;
    }
}
