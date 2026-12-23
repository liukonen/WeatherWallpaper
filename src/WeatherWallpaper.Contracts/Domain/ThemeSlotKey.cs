using System;

namespace WeatherWallpaper.Contracts.Domain
{
    public enum DayPeriod { Day, Night }
    public enum ThemeSlotKind { DayNight, Weather }

    public readonly struct ThemeSlotKey : IEquatable<ThemeSlotKey>
    {
        private ThemeSlotKey(ThemeSlotKind kind, DayPeriod period, WeatherCondition condition)
        {
            Kind = kind;
            Period = period;
            Condition = condition;
        }

        public ThemeSlotKind Kind { get; }
        public DayPeriod Period { get; }
        public WeatherCondition Condition { get; }

        public static ThemeSlotKey ForDayNight(DayPeriod period) => new ThemeSlotKey(ThemeSlotKind.DayNight, period, WeatherCondition.Unknown);
        public static ThemeSlotKey ForWeather(WeatherCondition condition, DayPeriod period)
        {
            if (condition == WeatherCondition.Unknown) throw new ArgumentException("A weather slot requires a known condition.", nameof(condition));
            return new ThemeSlotKey(ThemeSlotKind.Weather, period, condition);
        }

        public bool Equals(ThemeSlotKey other) => Kind == other.Kind && Period == other.Period && Condition == other.Condition;
        public override bool Equals(object? obj) => obj is ThemeSlotKey other && Equals(other);
        public override int GetHashCode() => (((int)Kind * 397) ^ (int)Period) * 397 ^ (int)Condition;
        public override string ToString() => Kind == ThemeSlotKind.DayNight
            ? "day-night/" + Period.ToString().ToLowerInvariant()
            : "weather/" + Condition.ToString().ToLowerInvariant() + "/" + Period.ToString().ToLowerInvariant();
    }
}
