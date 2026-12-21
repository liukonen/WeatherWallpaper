using System;
using System.IO;
using System.IO.Compression;
using System.Linq;

namespace WeatherWallpaper.Infrastructure.Themes
{
    public sealed class ZipThemeExporter
    {
        private readonly FileSystemThemeRepository _repository;

        public ZipThemeExporter(FileSystemThemeRepository repository) =>
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));

        public void Export(string themeId, string destinationZipPath)
        {
            if (string.IsNullOrWhiteSpace(destinationZipPath)) throw new ArgumentException("Destination path is required.", nameof(destinationZipPath));
            var theme = _repository.Catalog.Themes.TryGetValue(themeId, out var found)
                ? found : throw new InvalidOperationException("Theme is not installed: " + themeId);
            var themeDirectory = _repository.GetThemeDirectory(theme.Id);
            var files = Directory.EnumerateFiles(themeDirectory, "*", SearchOption.AllDirectories).ToArray();
            if (files.Length > ZipThemeImporter.MaximumEntries) throw new InvalidDataException("Theme has too many entries to export.");
            if (!files.Any(path => string.Equals(Path.GetFileName(path), "config.yml", StringComparison.Ordinal)))
                throw new InvalidDataException("Theme cannot be exported without config.yml.");

            var fullDestination = Path.GetFullPath(destinationZipPath);
            var outputDirectory = Path.GetDirectoryName(fullDestination);
            if (!string.IsNullOrEmpty(outputDirectory)) Directory.CreateDirectory(outputDirectory);
            var temporaryPath = fullDestination + ".tmp";
            try
            {
                using (var archive = ZipFile.Open(temporaryPath, ZipArchiveMode.Create))
                {
                    long total = 0;
                    foreach (var file in files)
                    {
                        var relative = file.Substring(Path.GetFullPath(themeDirectory).TrimEnd(Path.DirectorySeparatorChar).Length + 1)
                            .Replace(Path.DirectorySeparatorChar, '/');
                        var isConfig = string.Equals(relative, "config.yml", StringComparison.Ordinal);
                        if (!isConfig && !ZipThemeImporter.AllowedImageExtensions.Contains(Path.GetExtension(relative), StringComparer.OrdinalIgnoreCase))
                            throw new InvalidDataException("Theme directory contains a non-image asset: " + relative);
                        var size = new FileInfo(file).Length;
                        var sizeLimit = isConfig ? 256 * 1024 : ZipThemeImporter.MaximumEntryBytes;
                        if (size > sizeLimit || total + size > ZipThemeImporter.MaximumExpandedBytes)
                            throw new InvalidDataException("Theme exceeds export size limits.");
                        total += size;
                        archive.CreateEntryFromFile(file, relative, CompressionLevel.Optimal);
                    }
                }
                if (new FileInfo(temporaryPath).Length > ZipThemeImporter.MaximumArchiveBytes)
                    throw new InvalidDataException("Exported theme ZIP exceeds the compressed-size limit.");
                if (File.Exists(fullDestination)) File.Replace(temporaryPath, fullDestination, null);
                else File.Move(temporaryPath, fullDestination);
            }
            finally
            {
                if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
            }
        }
    }
}
