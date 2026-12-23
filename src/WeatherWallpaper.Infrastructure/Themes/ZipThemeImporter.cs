using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using WeatherWallpaper.Contracts.Domain;

namespace WeatherWallpaper.Infrastructure.Themes
{
    public sealed class ZipThemeImporter
    {
        internal static readonly string[] AllowedImageExtensions = { ".png", ".jpg", ".jpeg", ".bmp", ".gif" };
        public const int MaximumArchiveBytes = 64 * 1024 * 1024;
        public const int MaximumEntryBytes = 16 * 1024 * 1024;
        public const int MaximumExpandedBytes = 128 * 1024 * 1024;
        public const int MaximumEntries = 256;
        private const int MaximumConfigBytes = 256 * 1024;

        private readonly FileSystemThemeRepository _repository;
        private readonly ThemeConfigParser _parser;

        public ZipThemeImporter(FileSystemThemeRepository repository, ThemeConfigParser? parser = null)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _parser = parser ?? new ThemeConfigParser();
        }

        public ThemeManifest Import(string archivePath)
        {
            if (string.IsNullOrWhiteSpace(archivePath)) throw new ArgumentException("Archive path is required.", nameof(archivePath));
            var archiveInfo = new FileInfo(archivePath);
            if (!archiveInfo.Exists) throw new FileNotFoundException("Theme archive was not found.", archivePath);
            if (archiveInfo.Length > MaximumArchiveBytes) throw new InvalidDataException("Theme archive exceeds the compressed-size limit.");

            var staging = Path.Combine(_repository.ThemesRoot, ".staging-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(staging);
            try
            {
                var manifest = ExtractArchive(archivePath, staging);

                var destination = _repository.GetThemeDirectory(manifest.Id);
                if (Directory.Exists(destination)) throw new IOException("A theme with this id is already installed.");
                Directory.Move(staging, destination);
                _repository.RefreshCatalog();
                return manifest;
            }
            finally
            {
                if (Directory.Exists(staging)) Directory.Delete(staging, true);
            }
        }

        private ThemeManifest ExtractArchive(string archivePath, string staging)
        {
            using (var file = File.OpenRead(archivePath))
            using (var archive = new ZipArchive(file, ZipArchiveMode.Read, false))
            {
                ValidateArchiveEntries(archive);
                long totalBytes = 0;
                foreach (var entry in archive.Entries)
                    ExtractEntry(entry, staging, ref totalBytes);
            }

            var manifest = _parser.Parse(File.ReadAllText(Path.Combine(staging, "config.yml"), Encoding.UTF8));
            ThemeConfigParser.ValidateAssets(manifest, staging);
            return manifest;
        }

        private static void ValidateArchiveEntries(ZipArchive archive)
        {
            if (archive.Entries.Count == 0 || archive.Entries.Count > MaximumEntries)
                throw new InvalidDataException("Theme archive has an invalid number of entries.");
            var configs = archive.Entries.Where(entry => string.Equals(entry.FullName, "config.yml", StringComparison.Ordinal)).ToArray();
            if (configs.Length != 1) throw new InvalidDataException("Theme archive must contain exactly one root config.yml.");
        }

        private static void ExtractEntry(ZipArchiveEntry entry, string staging, ref long totalBytes)
        {
            var entryPath = ValidateEntryPath(staging, entry.FullName);
            if (IsSymbolicLink(entry)) throw new InvalidDataException("Symbolic links are not allowed in themes.");
            if (entry.FullName.EndsWith("/", StringComparison.Ordinal))
            {
                Directory.CreateDirectory(entryPath);
                return;
            }

            var isConfig = string.Equals(entry.FullName, "config.yml", StringComparison.Ordinal);
            ValidateEntryType(entry, isConfig);
            var perEntryLimit = isConfig ? MaximumConfigBytes : MaximumEntryBytes;
            ValidateEntrySize(entry, perEntryLimit, totalBytes);
            Directory.CreateDirectory(Path.GetDirectoryName(entryPath));
            totalBytes += CopyBounded(entry, entryPath, perEntryLimit);
            if (totalBytes > MaximumExpandedBytes)
                throw new InvalidDataException("Theme archive exceeds the expanded-size limit.");
            if (!isConfig) ThemeImageValidator.Validate(entryPath);
        }

        private static void ValidateEntryType(ZipArchiveEntry entry, bool isConfig)
        {
            if (!isConfig && !AllowedImageExtensions.Contains(Path.GetExtension(entry.FullName), StringComparer.OrdinalIgnoreCase))
                throw new InvalidDataException("Theme archives may contain only config.yml and allowed image files.");
        }

        private static void ValidateEntrySize(ZipArchiveEntry entry, int limit, long totalBytes)
        {
            if (entry.Length < 0 || entry.Length > limit)
                throw new InvalidDataException("Theme entry exceeds its size limit: " + entry.FullName);
            if (totalBytes + entry.Length > MaximumExpandedBytes)
                throw new InvalidDataException("Theme archive exceeds the expanded-size limit.");
        }

        private static string ValidateEntryPath(string root, string entryName)
        {
            if (string.IsNullOrWhiteSpace(entryName) || entryName.Contains("\\") || entryName.Contains(":") ||
                entryName.StartsWith("/", StringComparison.Ordinal) || entryName.StartsWith("\\", StringComparison.Ordinal))
                throw new InvalidDataException("Archive contains an unsafe path.");
            var normalized = entryName.EndsWith("/", StringComparison.Ordinal) ? entryName.Substring(0, entryName.Length - 1) : entryName;
            var segments = normalized.Split('/');
            if (segments.Any(segment => segment == ".." || segment == "." || string.IsNullOrWhiteSpace(segment)))
                throw new InvalidDataException("Archive contains a parent or empty path segment.");

            var rootPath = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            var destination = Path.GetFullPath(Path.Combine(rootPath, entryName.Replace('/', Path.DirectorySeparatorChar)));
            if (!destination.StartsWith(rootPath, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Archive path escaped the staging directory.");
            return destination;
        }

        private static bool IsSymbolicLink(ZipArchiveEntry entry)
        {
            var unixFileType = (entry.ExternalAttributes >> 16) & 0xF000;
            return unixFileType == 0xA000;
        }

        private static int CopyBounded(ZipArchiveEntry entry, string destination, int maximumBytes)
        {
            using (var input = entry.Open())
            using (var output = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                var buffer = new byte[81920];
                var copied = 0;
                int read;
                while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                {
                    copied += read;
                    if (copied > maximumBytes) throw new InvalidDataException("Theme entry expanded beyond its declared size.");
                    output.Write(buffer, 0, read);
                }
                return copied;
            }
        }
    }
}
