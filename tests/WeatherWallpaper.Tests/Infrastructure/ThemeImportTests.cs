using System;
using System.IO;
using System.IO.Compression;
using System.Drawing;
using System.Text;
using FluentAssertions;
using Moq;
using WeatherWallpaper.Contracts.Abstractions;
using WeatherWallpaper.Contracts.Domain;
using WeatherWallpaper.Infrastructure.Themes;
using Xunit;

namespace WeatherWallpaper.Tests.Infrastructure
{
    public class ThemeImportTests
    {
        private const string ValidConfig = @"
schemaVersion: 1
id: ocean
name: Ocean
slots:
  dayNight:
    day: images/day.png
    night: images/night.png
  weather:
    clear:
      day: images/clear.png
fallbacks:
  weatherToDayNight: true
";

        [Fact]
        public void RepositorySeedsValidDefaultAndSwapsImmutableCatalogOnThemeUnload()
        {
            var root = CreateTempDirectory();
            try
            {
                var repository = new FileSystemThemeRepository(root, Settings());
                var before = repository.Catalog;
                var dayPath = repository.GetAssetPath(repository.DefaultTheme, "images/day.png");

                File.Exists(dayPath).Should().BeTrue();
                new FileInfo(dayPath).Length.Should().BeGreaterThan(0);
                using (var image = Image.FromFile(dayPath)) image.Width.Should().Be(1);
                repository.Catalog.Should().BeSameAs(before);
                repository.DefaultTheme.Slots.Should().ContainKey(ThemeSlotKey.ForDayNight(DayPeriod.Day));
            }
            finally { Directory.Delete(root, true); }
        }

        [Fact]
        public void CustomSlotSwapAndUnloadFallBackToDefaultCatalog()
        {
            var root = CreateTempDirectory();
            var source = Path.Combine(root, "selected.png");
            var themesRoot = Path.Combine(root, "Themes");
            File.WriteAllBytes(source, Png);
            try
            {
                var settings = new Mock<IAppSettings>();
                string? activeId = null;
                settings.Setup(value => value.Get("Theme.Active")).Returns(() => activeId);
                settings.Setup(value => value.Set("Theme.Active", It.IsAny<string>()))
                    .Callback<string, string>((_, id) => activeId = id);
                var repository = new FileSystemThemeRepository(themesRoot, settings.Object);
                repository.SetSlotImage(ThemeSlotKey.ForWeather(WeatherCondition.Rain, DayPeriod.Day), source);
                var customCatalog = repository.Catalog;

                repository.ActiveTheme.Id.Should().Be("custom");
                repository.ActiveTheme.Slots.Should().ContainKey(ThemeSlotKey.ForWeather(WeatherCondition.Rain, DayPeriod.Day));
                repository.Unload("custom").Should().BeTrue();
                repository.ActiveTheme.Id.Should().Be("default");
                customCatalog.ActiveTheme.Id.Should().Be("custom");
            }
            finally { Directory.Delete(root, true); }
        }

        [Fact]
        public void RepositoryAssetResolverRejectsTraversal()
        {
            var root = CreateTempDirectory();
            try
            {
                var repository = new FileSystemThemeRepository(Path.Combine(root, "Themes"), Settings());
                Action act = () => repository.GetAssetPath(repository.DefaultTheme, "../escape.png");
                act.Should().Throw<InvalidDataException>();
            }
            finally { Directory.Delete(root, true); }
        }

        [Fact]
        public void ZipImporterInstallsConfigThemeBesideDefault()
        {
            var root = CreateTempDirectory();
            var zip = Path.Combine(root, "ocean.zip");
            var themesRoot = Path.Combine(root, "Themes");
            try
            {
                CreateZip(zip, ("config.yml", ValidConfig), ("images/day.png", Png),
                    ("images/night.png", Png), ("images/clear.png", Png));
                var repository = new FileSystemThemeRepository(themesRoot, Settings());

                var imported = new ZipThemeImporter(repository).Import(zip);

                imported.Id.Should().Be("ocean");
                Directory.Exists(Path.Combine(themesRoot, "default")).Should().BeTrue();
                Directory.Exists(Path.Combine(themesRoot, "ocean")).Should().BeTrue();
                repository.Catalog.Themes.Should().ContainKey("ocean");
            }
            finally { Directory.Delete(root, true); }
        }

        [Fact]
        public void ZipExporterAlwaysIncludesRootConfigAndCanBeReimported()
        {
            var root = CreateTempDirectory();
            var sourceZip = Path.Combine(root, "source-theme.zip");
            var archivePath = Path.Combine(root, "ocean-theme.zip");
            try
            {
                CreateZip(sourceZip, ("config.yml", ValidConfig), ("images/day.png", Png),
                    ("images/night.png", Png), ("images/clear.png", Png));
                var repository = new FileSystemThemeRepository(Path.Combine(root, "FirstThemes"), Settings());
                new ZipThemeImporter(repository).Import(sourceZip);
                new ZipThemeExporter(repository).Export("ocean", archivePath);
                using (var archive = ZipFile.OpenRead(archivePath))
                    archive.Entries.Should().Contain(entry => entry.FullName == "config.yml");

                var secondRepository = new FileSystemThemeRepository(Path.Combine(root, "SecondThemes"), Settings());
                new ZipThemeImporter(secondRepository).Import(archivePath).Id.Should().Be("ocean");
            }
            finally { Directory.Delete(root, true); }
        }

        [Fact]
        public void ZipImporterRejectsParentTraversalBeforeWritingOutsideThemesRoot()
        {
            var root = CreateTempDirectory();
            var zip = Path.Combine(root, "unsafe.zip");
            var themesRoot = Path.Combine(root, "Themes");
            var escaped = Path.Combine(root, "escape.png");
            try
            {
                CreateZip(zip, ("config.yml", ValidConfig), ("../escape.png", Png));
                var repository = new FileSystemThemeRepository(themesRoot, Settings());

                Action act = () => new ZipThemeImporter(repository).Import(zip);

                act.Should().Throw<InvalidDataException>().WithMessage("*path*");
                File.Exists(escaped).Should().BeFalse();
                Directory.GetDirectories(themesRoot, ".staging-*" ).Should().BeEmpty();
            }
            finally { Directory.Delete(root, true); }
        }

        [Fact]
        public void ZipImporterRejectsSymbolicLinkEntries()
        {
            var root = CreateTempDirectory();
            var zip = Path.Combine(root, "symlink.zip");
            try
            {
                using (var archive = ZipFile.Open(zip, ZipArchiveMode.Create))
                {
                    var entry = archive.CreateEntry("images/link.png");
                    entry.ExternalAttributes = 0xA000 << 16;
                    using (var output = entry.Open()) output.Write(Png, 0, Png.Length);
                    var config = archive.CreateEntry("config.yml");
                    using (var writer = new StreamWriter(config.Open())) writer.Write(ValidConfig);
                }
                var repository = new FileSystemThemeRepository(Path.Combine(root, "Themes"), Settings());

                Action act = () => new ZipThemeImporter(repository).Import(zip);

                act.Should().Throw<InvalidDataException>().WithMessage("*Symbolic links*");
            }
            finally { Directory.Delete(root, true); }
        }

        [Fact]
        public void ZipImporterRejectsCompressedArchivesAboveArchiveLimit()
        {
            var root = CreateTempDirectory();
            var oversized = Path.Combine(root, "large.zip");
            try
            {
                using (var file = new FileStream(oversized, FileMode.CreateNew))
                    file.SetLength(ZipThemeImporter.MaximumArchiveBytes + 1L);
                var repository = new FileSystemThemeRepository(Path.Combine(root, "Themes"), Settings());

                Action act = () => new ZipThemeImporter(repository).Import(oversized);

                act.Should().Throw<InvalidDataException>().WithMessage("*compressed-size limit*");
            }
            finally { Directory.Delete(root, true); }
        }

        [Fact]
        public void ZipImporterRejectsScriptsAndArchivesWithoutConfig()
        {
            var root = CreateTempDirectory();
            var scriptZip = Path.Combine(root, "script.zip");
            var missingConfigZip = Path.Combine(root, "missing.zip");
            try
            {
                CreateZip(scriptZip, ("config.yml", ValidConfig), ("images/day.png", Png),
                    ("images/night.png", Png), ("run.dll", new string('x', 16)));
                CreateZip(missingConfigZip, ("image.png", Png));
                var repository = new FileSystemThemeRepository(Path.Combine(root, "Themes"), Settings());

                Action script = () => new ZipThemeImporter(repository).Import(scriptZip);
                Action missing = () => new ZipThemeImporter(repository).Import(missingConfigZip);

                script.Should().Throw<InvalidDataException>().WithMessage("*only config.yml*");
                missing.Should().Throw<InvalidDataException>().WithMessage("*config.yml*");
            }
            finally { Directory.Delete(root, true); }
        }

        [Fact]
        public void ZipImporterRejectsImageExtensionWithNonImageContent()
        {
            var root = CreateTempDirectory();
            var zip = Path.Combine(root, "fake-image.zip");
            try
            {
                CreateZip(zip, ("config.yml", ValidConfig), ("images/day.png", "not a PNG"));
                var repository = new FileSystemThemeRepository(Path.Combine(root, "Themes"), Settings());

                Action act = () => new ZipThemeImporter(repository).Import(zip);

                act.Should().Throw<InvalidDataException>().WithMessage("*decodable image*");
            }
            finally { Directory.Delete(root, true); }
        }

        [Fact]
        public void ZipImporterEnforcesEntryCountAndPerEntryExpansionLimits()
        {
            var root = CreateTempDirectory();
            var countZip = Path.Combine(root, "many.zip");
            var sizeZip = Path.Combine(root, "oversized.zip");
            try
            {
                using (var archive = ZipFile.Open(countZip, ZipArchiveMode.Create))
                    for (var index = 0; index <= ZipThemeImporter.MaximumEntries; index++)
                        archive.CreateEntry("images/" + index + ".png");

                CreateZip(sizeZip, ("config.yml", ValidConfig),
                    ("images/day.png", new string('x', ZipThemeImporter.MaximumEntryBytes + 1)));
                var repository = new FileSystemThemeRepository(Path.Combine(root, "Themes"), Settings());

                Action count = () => new ZipThemeImporter(repository).Import(countZip);
                Action size = () => new ZipThemeImporter(repository).Import(sizeZip);

                count.Should().Throw<InvalidDataException>().WithMessage("*number of entries*");
                size.Should().Throw<InvalidDataException>().WithMessage("*size limit*");
            }
            finally { Directory.Delete(root, true); }
        }

        [Fact]
        public void LegacyXmlThemeConvertsToConfigAndDoesNotKeepThemeXml()
        {
            var root = CreateTempDirectory();
            var source = Path.Combine(root, "legacy");
            var themes = Path.Combine(root, "Themes");
            Directory.CreateDirectory(source);
            try
            {
                File.WriteAllBytes(Path.Combine(source, "clear-day.png"), Png);
                File.WriteAllBytes(Path.Combine(source, "clear-night.png"), Png);
                File.WriteAllText(Path.Combine(source, "theme.xml"),
                    "<root><day-Clear>clear-day.png</day-Clear><night-Clear>clear-night.png</night-Clear></root>");
                var repository = new FileSystemThemeRepository(themes, Settings());

                var converted = new LegacyThemeImporter(repository).ImportLegacyDirectory(source, "legacy", "Legacy");

                converted.Slots.Should().ContainKey(ThemeSlotKey.ForWeather(WeatherCondition.Clear, DayPeriod.Day));
                converted.Slots[ThemeSlotKey.ForDayNight(DayPeriod.Day)].Should().Be("images/clear-day.png");
                File.Exists(Path.Combine(themes, "legacy", "theme.xml")).Should().BeFalse();
                File.Exists(Path.Combine(themes, "legacy", "config.yml")).Should().BeTrue();
            }
            finally { Directory.Delete(root, true); }
        }

        [Fact]
        public void LegacyImporterHandlesLooseNamedImages()
        {
            var root = CreateTempDirectory();
            var source = Path.Combine(root, "loose");
            Directory.CreateDirectory(source);
            try
            {
                File.WriteAllBytes(Path.Combine(source, "day-Clear.png"), Png);
                File.WriteAllBytes(Path.Combine(source, "night-Clear.png"), Png);
                var repository = new FileSystemThemeRepository(Path.Combine(root, "Themes"), Settings());

                var manifest = new LegacyThemeImporter(repository).ImportLegacyDirectory(source, "loose", "Loose");

                manifest.Slots.Should().ContainKey(ThemeSlotKey.ForWeather(WeatherCondition.Clear, DayPeriod.Day));
                manifest.Slots.Should().ContainKey(ThemeSlotKey.ForWeather(WeatherCondition.Clear, DayPeriod.Night));
            }
            finally { Directory.Delete(root, true); }
        }

        [Fact]
        public void LegacyImporterRejectsDtdAndExternalEntities()
        {
            var root = CreateTempDirectory();
            var source = Path.Combine(root, "legacy");
            Directory.CreateDirectory(source);
            try
            {
                File.WriteAllText(Path.Combine(source, "theme.xml"),
                    "<!DOCTYPE root [<!ENTITY x SYSTEM 'file:///c:/windows/win.ini'>]><root><day-Clear>&x;</day-Clear></root>");
                var repository = new FileSystemThemeRepository(Path.Combine(root, "Themes"), Settings());

                Action act = () => new LegacyThemeImporter(repository).ImportLegacyDirectory(source, "unsafe", "Unsafe");

                act.Should().Throw<System.Xml.XmlException>();
                Directory.Exists(Path.Combine(root, "Themes", "unsafe")).Should().BeFalse();
            }
            finally { Directory.Delete(root, true); }
        }

        [Fact]
        public void LegacyZipIsConvertedAndInstalledAsConfigTheme()
        {
            var root = CreateTempDirectory();
            var archive = Path.Combine(root, "legacy.zip");
            try
            {
                CreateZip(archive, ("theme.xml", "<root><day-Clear>day.png</day-Clear><night-Clear>night.png</night-Clear></root>"),
                    ("day.png", Png), ("night.png", Png));
                var repository = new FileSystemThemeRepository(Path.Combine(root, "Themes"), Settings());

                var imported = new LegacyThemeImporter(repository).ImportLegacyArchive(archive, "legacy-archive", "Legacy Archive");

                imported.Id.Should().Be("legacy-archive");
                File.Exists(Path.Combine(root, "Themes", "legacy-archive", "config.yml")).Should().BeTrue();
                File.Exists(Path.Combine(root, "Themes", "legacy-archive", "theme.xml")).Should().BeFalse();
            }
            finally { Directory.Delete(root, true); }
        }

        [Fact]
        public void LegacyZipRejectsZipSlipEntries()
        {
            var root = CreateTempDirectory();
            var archive = Path.Combine(root, "unsafe-legacy.zip");
            try
            {
                CreateZip(archive, ("theme.xml", "<root />"), ("../escape.png", Png));
                var repository = new FileSystemThemeRepository(Path.Combine(root, "Themes"), Settings());

                Action act = () => new LegacyThemeImporter(repository).ImportLegacyArchive(archive, "unsafe", "Unsafe");

                act.Should().Throw<InvalidDataException>().WithMessage("*path*");
                File.Exists(Path.Combine(root, "escape.png")).Should().BeFalse();
            }
            finally { Directory.Delete(root, true); }
        }

        [Fact]
        public void LegacyArchiveLimitAllowsArchivesLargerThanTheNewThemeZipLimit()
        {
            LegacyThemeImporter.MaximumLegacyArchiveBytes.Should().BeGreaterThan(ZipThemeImporter.MaximumArchiveBytes);
            Action allowed = () => LegacyThemeImporter.ValidateArchiveSize(ZipThemeImporter.MaximumArchiveBytes + 1L);
            allowed.Should().NotThrow();

            Action rejected = () => LegacyThemeImporter.ValidateArchiveSize(LegacyThemeImporter.MaximumLegacyArchiveBytes + 1L);
            rejected.Should().Throw<InvalidDataException>().WithMessage("*compressed-size limit*");
        }

        [Fact]
        public void ThemeConfigRejectsTraversalAndInvalidIdentifiers()
        {
            var parser = new ThemeConfigParser();
            Action traversal = () => parser.Parse(ValidConfig.Replace("images/day.png", "../outside.png"));
            Action id = () => parser.Parse(ValidConfig.Replace("id: ocean", "id: ../evil"));

            traversal.Should().Throw<InvalidDataException>();
            id.Should().Throw<InvalidDataException>().WithMessage("*Theme id*");
        }

        [Fact]
        public void ThemeConfigCanDisableWeatherToDayNightFallback()
        {
            var manifest = new ThemeConfigParser().Parse(ValidConfig.Replace("weatherToDayNight: true", "weatherToDayNight: false"));

            manifest.Fallbacks.Should().BeEmpty();
        }

        private static IAppSettings Settings() => new Mock<IAppSettings>().Object;

        private static string CreateTempDirectory()
        {
            var path = Path.Combine(Path.GetTempPath(), "WeatherWallpaper.Tests." + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            return path;
        }

        private static void CreateZip(string path, params (string Name, object Content)[] entries)
        {
            using (var archive = ZipFile.Open(path, ZipArchiveMode.Create))
            {
                foreach (var entry in entries)
                {
                    var zipEntry = archive.CreateEntry(entry.Name);
                    using (var stream = zipEntry.Open())
                    {
                        var bytes = entry.Content is byte[] raw ? raw : Encoding.UTF8.GetBytes((string)entry.Content);
                        stream.Write(bytes, 0, bytes.Length);
                    }
                }
            }
        }

        private static readonly byte[] Png = Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+/pyoAAAAASUVORK5CYII=");
    }
}
