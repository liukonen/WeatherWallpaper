using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.ComponentModel;
using Microsoft.Win32;
using System.Linq;
using WeatherWallpaper.Contracts.Abstractions;
using WeatherWallpaper.Infrastructure.Themes;

namespace WeatherWallpaper.Infrastructure.Wallpaper
{
    public sealed class Win32WallpaperChanger : IWallpaperChanger
    {
        internal const int MaximumSnapshotFiles = 32;
        private const uint SpiSetDesktopWallpaper = 20;
        private const uint SpifUpdateIniFile = 0x01;
        private const uint SpifSendWinIniChange = 0x02;
        private readonly string _snapshotDirectory;
        private string? _lastSource;
        private DateTime _lastSourceWriteUtc;
        private long _lastSourceLength;
        private string? _lastSnapshot;
        // Cache validated image paths keyed by (path + LastWriteTimeUtc + Length) so the heavy
        // ThemeImageValidator.Validate() (which loads the image into memory via Image.FromFile)
        // runs only once per unchanged file.
        private readonly Dictionary<string, (DateTime LastWrite, long Length)> _validatedImages = new Dictionary<string, (DateTime LastWrite, long Length)>(StringComparer.OrdinalIgnoreCase);

        public string? LastAppliedSnapshot => _lastSnapshot;

        public Win32WallpaperChanger(string? snapshotDirectory = null)
        {
            _snapshotDirectory = snapshotDirectory ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "WeatherWallpaper", "WallpaperSnapshots");
        }

        public string? GetCurrentWallpaper()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop");
                if (key != null)
                {
                    var wallpaper = key.GetValue("Wallpaper");
                    return wallpaper?.ToString();
                }
            }
            catch (System.Security.SecurityException ex)
            {
                System.Diagnostics.Trace.TraceWarning("Failed to read wallpaper registry key: {0}", ex.Message);
                return null;
            }
            catch (IOException ex)
            {
                System.Diagnostics.Trace.TraceWarning("I/O error reading wallpaper registry key: {0}", ex.Message);
                return null;
            }
            catch (UnauthorizedAccessException ex)
            {
                System.Diagnostics.Trace.TraceWarning("Access denied reading wallpaper registry key: {0}", ex.Message);
                return null;
            }
            return null;
        }

        public void Apply(string imagePath)
        {
            if (string.IsNullOrWhiteSpace(imagePath) || !File.Exists(imagePath))
                throw new FileNotFoundException("Wallpaper image was not found.", imagePath);

            var extension = Path.GetExtension(imagePath);
            if (!ZipThemeImporter.AllowedImageExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
                throw new InvalidDataException("Wallpaper image extension is not supported.");
            ValidateImageLightly(imagePath);

            Directory.CreateDirectory(_snapshotDirectory);
            var sourceInfo = new FileInfo(imagePath);
            var snapshot = _lastSnapshot;
            if (snapshot == null || !File.Exists(snapshot) || !string.Equals(_lastSource, imagePath, StringComparison.OrdinalIgnoreCase) ||
                _lastSourceWriteUtc != sourceInfo.LastWriteTimeUtc || _lastSourceLength != sourceInfo.Length)
            {
                snapshot = Path.Combine(_snapshotDirectory, Guid.NewGuid().ToString("N") + extension);
                File.Copy(imagePath, snapshot, false);
                _lastSource = imagePath;
                _lastSourceWriteUtc = sourceInfo.LastWriteTimeUtc;
                _lastSourceLength = sourceInfo.Length;
                _lastSnapshot = snapshot;
            }

            using (var key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop", writable: true))
            {
                key?.SetValue("WallpaperStyle", "2");
                key?.SetValue("TileWallpaper", "0");
            }

            if (!SystemParametersInfo(SpiSetDesktopWallpaper, 0, snapshot, SpifUpdateIniFile | SpifSendWinIniChange))
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Windows rejected the wallpaper change.");

            PruneSnapshots(_snapshotDirectory, snapshot, MaximumSnapshotFiles);
        }

        /// <summary>
        /// Validates an image path once per unchanged file. Skips re-validation if the file's
        /// LastWriteTime and Length match a previously validated entry, avoiding repeated
        /// memory-heavy loads via ThemeImageValidator.Validate().
        /// </summary>
        private void ValidateImageLightly(string imagePath)
        {
            var info = new FileInfo(imagePath);

            if (_validatedImages.TryGetValue(imagePath, out var lastValidated) &&
                lastValidated.LastWrite == info.LastWriteTimeUtc &&
                lastValidated.Length == info.Length)
            {
                return;
            }

            ThemeImageValidator.Validate(imagePath);
            _validatedImages[imagePath] = (info.LastWriteTimeUtc, info.Length);
        }

        internal static void PruneSnapshots(string directory, string activeSnapshot, int maximumFiles)
        {
            if (string.IsNullOrWhiteSpace(directory)) throw new ArgumentException("Snapshot directory is required.", nameof(directory));
            if (string.IsNullOrWhiteSpace(activeSnapshot)) throw new ArgumentException("Active snapshot path is required.", nameof(activeSnapshot));
            if (maximumFiles < 1) throw new ArgumentOutOfRangeException(nameof(maximumFiles));
            if (!Directory.Exists(directory)) return;

            try
            {
                var obsolete = Directory.EnumerateFiles(directory)
                    .Where(path => !string.Equals(Path.GetFullPath(path), Path.GetFullPath(activeSnapshot), StringComparison.OrdinalIgnoreCase))
                    .Select(path => new FileInfo(path))
                    .OrderByDescending(file => file.LastWriteTimeUtc)
                    .Skip(maximumFiles - 1)
                    .ToArray();

                foreach (var file in obsolete)
                {
                    try { file.Delete(); }
                    catch (IOException) { continue; }
                    catch (UnauthorizedAccessException) { continue; }
                }
            }
            catch (IOException) { return; }
            catch (UnauthorizedAccessException) { return; }
            catch (System.Security.SecurityException) { return; }
        }

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SystemParametersInfo(uint action, uint parameter, string value, uint flags);
    }
}
