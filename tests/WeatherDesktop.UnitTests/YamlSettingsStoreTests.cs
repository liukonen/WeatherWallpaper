using System;
using System.Collections.Generic;
using System.IO;
using WeatherDesktop.Infrastructure.Services;
using Xunit;

namespace WeatherDesktop.UnitTests
{
    public class YamlSettingsStoreTests
    {
        [Fact]
        public void FirstAccessImportsLegacySettingsAndPersistsThemAsYaml()
        {
            var directory = CreateTestDirectory();
            var path = Path.Combine(directory, "settings.yaml");
            var legacy = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Weatherapp"] = "GovWeather3",
                ["APIKey"] = "dpapi-encrypted-value",
                ["ImagePath"] = "C:\\Users\\Example\\Pictures\\sky:blue #1.png"
            };

            try
            {
                var migratingStore = new YamlSettingsStore(path, () => legacy);

                Assert.Equal("GovWeather3", migratingStore.Read("weatherapp"));
                Assert.Equal("dpapi-encrypted-value", migratingStore.Read("APIKey"));
                Assert.True(File.Exists(path));

                var reloadedStore = new YamlSettingsStore(path, () =>
                    throw new InvalidOperationException("Legacy settings must only be consulted during import."));

                Assert.Equal("C:\\Users\\Example\\Pictures\\sky:blue #1.png", reloadedStore.Read("ImagePath"));
                reloadedStore.Write("NewSetting", "value with: punctuation # and spaces");
                Assert.Equal("value with: punctuation # and spaces", reloadedStore.Read("NewSetting"));
                reloadedStore.Remove("Weatherapp");
                Assert.Null(reloadedStore.Read("Weatherapp"));
            }
            finally
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }

        private static string CreateTestDirectory()
        {
            var path = Path.Combine(Path.GetTempPath(), "WeatherDesktop.UnitTests." + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            return path;
        }
    }
}
