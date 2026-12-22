using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using FluentAssertions;
using Moq;
using WeatherWallpaper.Contracts.Abstractions;
using WeatherWallpaper.Contracts.Domain;
using WeatherWallpaper.Infrastructure.Locations;
using WeatherWallpaper.Infrastructure.Providers;
using WeatherWallpaper.Infrastructure.Services;
using WeatherWallpaper.Infrastructure.Wallpaper;
using Xunit;

namespace WeatherWallpaper.Tests.Infrastructure
{
    public class InfrastructureServiceTests
    {
        [Fact]
        public void DpapiProtectorRoundTripsSecretByPurpose()
        {
            var protector = new DpapiProtector();
            var encrypted = protector.Protect("test-secret", "OpenWeather.ApiKey");

            encrypted.Should().NotContain("test-secret");
            protector.Unprotect(encrypted, "OpenWeather.ApiKey").Should().Be("test-secret");
            Action wrongPurpose = () => protector.Unprotect(encrypted, "different-key");
            wrongPurpose.Should().Throw<System.Security.Cryptography.CryptographicException>();
        }

        [Fact]
        public void YamlAppSettingsStorePersistsLocationModeAndDpapiSecret()
        {
            var directory = CreateTempDirectory();
            var path = Path.Combine(directory, "settings.yaml");
            try
            {
                var store = new YamlAppSettingsStore(path, importLegacy: false);
                store.Set("OpenWeather.ApiKey", "super-secret-value");
                store.SetLocation(new GeoPoint(35.5, -120.25));
                store.SetWallpaperMode(WallpaperMode.DayNightOnly);

                var persisted = File.ReadAllText(path);
                persisted.Should().NotContain("super-secret-value");
                var reloaded = new YamlAppSettingsStore(path, importLegacy: false);
                reloaded.Get("OpenWeather.ApiKey").Should().Be("super-secret-value");
                reloaded.GetLocation().Should().Be(new GeoPoint(35.5, -120.25));
                reloaded.GetWallpaperMode().Should().Be(WallpaperMode.DayNightOnly);
            }
            finally { Directory.Delete(directory, true); }
        }

        [Fact]
        public void YamlSettingsMigrationReadsLegacyEncryptedCoordinatesWithoutTouchingRealProfile()
        {
            var directory = CreateTempDirectory();
            var oldPath = Path.Combine(directory, "old-settings.yaml");
            var newPath = Path.Combine(directory, "new-settings.yaml");
            try
            {
                var cipher = Convert.ToBase64String(ProtectedData.Protect(Encoding.Unicode.GetBytes("47.5,-122.3"),
                    Encoding.Unicode.GetBytes("LatLong"), DataProtectionScope.LocalMachine));
                File.WriteAllText(oldPath, "LatLong: '" + cipher + "'\r\nWeatherapp: GovWeather3\r\n");
                var store = new YamlAppSettingsStore(newPath, importLegacy: true, legacySettingsPath: oldPath);

                store.GetLocation().Should().Be(new GeoPoint(47.5, -122.3));
                store.Get("Weatherapp").Should().Be("GovWeather3");
                File.Exists(newPath).Should().BeTrue();
            }
            finally { Directory.Delete(directory, true); }
        }

        [Fact]
        public void YamlSettingsRejectsDamagedDocument()
        {
            var directory = CreateTempDirectory();
            var path = Path.Combine(directory, "settings.yaml");
            try
            {
                File.WriteAllText(path, "[broken");
                var store = new YamlAppSettingsStore(path, importLegacy: false);
                Action act = () => store.Get("any");
                act.Should().Throw<InvalidDataException>();
            }
            finally { Directory.Delete(directory, true); }
        }

        [Fact]
        public void MemoryCacheAdapterStoresAndRemovesItems()
        {
            var cache = new MemoryCacheAdapter();
            var key = "WeatherWallpaper.Tests." + Guid.NewGuid().ToString("N");
            cache.Set(key, "cached", TimeSpan.FromMinutes(1));
            cache.TryGet<string>(key, out var value).Should().BeTrue();
            value.Should().Be("cached");
            cache.Remove(key);
            cache.TryGet<string>(key, out _).Should().BeFalse();
        }

        [Fact]
        public void WallpaperSnapshotCleanupKeepsTheActiveSnapshotAndCapsDiskFiles()
        {
            var directory = CreateTempDirectory();
            try
            {
                var snapshots = Enumerable.Range(0, 40)
                    .Select(index => Path.Combine(directory, "snapshot-" + index + ".png"))
                    .ToArray();
                foreach (var path in snapshots) File.WriteAllBytes(path, new byte[] { 1, 2, 3 });

                var active = snapshots[0];
                File.SetLastWriteTimeUtc(active, DateTime.UtcNow.AddDays(-100));
                for (var index = 1; index < snapshots.Length; index++)
                    File.SetLastWriteTimeUtc(snapshots[index], DateTime.UtcNow.AddMinutes(index));

                Win32WallpaperChanger.PruneSnapshots(directory, active, Win32WallpaperChanger.MaximumSnapshotFiles);

                Directory.GetFiles(directory).Should().HaveCount(Win32WallpaperChanger.MaximumSnapshotFiles);
                File.Exists(active).Should().BeTrue("the active wallpaper must never be pruned");
            }
            finally { Directory.Delete(directory, true); }
        }

        [Fact]
        public void SystemClockReturnsAnOffsetAwareCurrentTime()
        {
            var before = DateTimeOffset.Now.AddSeconds(-1);
            var actual = new SystemClock().Now;
            actual.Should().BeAfter(before);
            actual.Offset.Should().Be(DateTimeOffset.Now.Offset);
        }

        [Fact]
        public void HttpWebClientRejectsInsecureUrlsBeforeMakingRequest()
        {
            Action act = () => new HttpWebClient().Get(new Uri("http://example.test"), "test");
            act.Should().Throw<InvalidOperationException>().WithMessage("*HTTPS*");
        }

        [Fact]
        public void IpLocationProviderMapsCoordinatesAndRejectsMalformedResponse()
        {
            var web = new Mock<IWebClient>();
            web.Setup(client => client.Get(It.IsAny<Uri>(), It.IsAny<string>()))
                .Returns("{\"latitude\":37.4,\"longitude\":-122.1,\"city\":\"Mountain View\"}");
            var provider = new IpLocationProvider(web.Object, new Mock<IAppSettings>().Object);

            provider.TryGetLocation().Should().Be(new GeoPoint(37.4, -122.1));
            web.Setup(client => client.Get(It.IsAny<Uri>(), It.IsAny<string>())).Returns("{\"error\":true}");
            provider.TryGetLocation().Should().BeNull();
            web.Setup(client => client.Get(It.IsAny<Uri>(), It.IsAny<string>()))
                .Throws(new System.Net.WebException("offline"));
            provider.TryGetLocation().Should().BeNull("network failures should allow the app to continue to manual location entry");
        }

        [Fact]
        public void FlatFileLocationProviderLooksUpOnlyAValidatedFiveDigitZip()
        {
            var directory = CreateTempDirectory();
            var file = Path.Combine(directory, "zips.csv");
            try
            {
                File.WriteAllText(file, "Zip;City;State;Latitude;Longitude\r\n01234;Example;WA;47.5;-122.3\r\n");
                var settings = new Mock<IAppSettings>();
                settings.Setup(x => x.Get("Location.ZipCode")).Returns("01234");
                var provider = new FlatFileLocationProvider(settings.Object, file);

                provider.TryGetLocation().Should().Be(new GeoPoint(47.5, -122.3));
                settings.Setup(x => x.Get("Location.ZipCode")).Returns("+1234");
                provider.TryGetLocation().Should().BeNull();
            }
            finally { Directory.Delete(directory, true); }
        }

        [Fact]
        public void OpenWeatherProviderMapsCoordinatePayload()
        {
            var settings = new Mock<IAppSettings>();
            settings.Setup(x => x.Get("OpenWeather.ApiKey")).Returns("api-key");
            var web = new Mock<IWebClient>();
            web.Setup(client => client.Get(It.Is<Uri>(uri => uri.ToString().Contains("lat=1.25") && uri.ToString().Contains("lon=2.5")), It.IsAny<string>()))
                .Returns("{\"dt\":1780315200,\"weather\":[{\"id\":500,\"description\":\"light rain\"}],\"main\":{\"temp\":17.5}}");

            var snapshot = new OpenWeatherProvider(web.Object, settings.Object)
                .GetCurrent(new GeoPoint(1.25, 2.5), DateTimeOffset.UtcNow);

            snapshot.Condition.Should().Be(WeatherCondition.Rain);
            snapshot.TemperatureCelsius.Should().Be(17.5);
        }

        [Fact]
        public void SunRiseSetProviderMapsApiResponse()
        {
            var web = new Mock<IWebClient>();
            web.Setup(client => client.Get(It.IsAny<Uri>(), It.IsAny<string>()))
                .Returns("{\"status\":\"OK\",\"results\":{\"sunrise\":\"2026-06-01T11:00:00+00:00\",\"sunset\":\"2026-06-01T20:00:00+00:00\"}}");

            var window = new SunRiseSetWeatherProvider(web.Object)
                .GetSunWindow(new GeoPoint(47, -122), DateTimeOffset.UtcNow);

            window.Sunrise.Hour.Should().Be(11);
            window.Sunset.Hour.Should().Be(20);
        }

        private static string CreateTempDirectory()
        {
            var path = Path.Combine(Path.GetTempPath(), "WeatherWallpaper.Tests." + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            return path;
        }
    }
}
