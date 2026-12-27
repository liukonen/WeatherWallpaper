namespace WeatherWallpaper.Contracts.Abstractions
{
    public interface IWallpaperChanger
    {
        void Apply(string imagePath);
        /// <summary>
        /// Returns the path of the wallpaper currently set on the desktop,
        /// or null if it cannot be determined.
        /// </summary>
        string? GetCurrentWallpaper();
        /// <summary>
        /// Returns the path of the last applied wallpaper snapshot,
        /// or null if no wallpaper has been applied yet in this process.
        /// </summary>
        string? LastAppliedSnapshot { get; }
    }
}
