using FluentAssertions;
using Moq;
using WeatherWallpaper.Contracts.Abstractions;
using WeatherWallpaper.Contracts.Domain;
using WeatherWallpaper.Core.Services;
using WeatherWallpaper.Tests.TestSupport;
using Xunit;

namespace WeatherWallpaper.Tests.Core
{
    public class ThemeResolverTests
    {
        [Fact]
        public void MissingWeatherSlotFallsBackToDayNightSlotInActiveTheme()
        {
            var active = TestThemes.Theme("user", "User", "user-day.png", "user-night.png");
            var repository = new Mock<IThemeRepository>();
            repository.SetupGet(x => x.ActiveTheme).Returns(active);
            repository.SetupGet(x => x.DefaultTheme).Returns(TestThemes.Theme("default", "Default"));
            repository.Setup(x => x.GetAssetPath(active, "user-night.png")).Returns("themes/user/user-night.png");

            var resolved = new ThemeResolver(repository.Object).Resolve(ThemeSlotKey.ForWeather(WeatherCondition.Snow, DayPeriod.Night));
            resolved.ThemeId.Should().Be("user");
            resolved.ImagePath.Should().Be("themes/user/user-night.png");
        }

        [Fact]
        public void MissingActivePeriodFallsBackToDefaultTheme()
        {
            var active = new ThemeManifest("partial", "Partial", new System.Collections.Generic.Dictionary<ThemeSlotKey, string>());
            var fallback = TestThemes.Theme("default", "Default");
            var repository = new Mock<IThemeRepository>();
            repository.SetupGet(x => x.ActiveTheme).Returns(active);
            repository.SetupGet(x => x.DefaultTheme).Returns(fallback);
            repository.Setup(x => x.GetAssetPath(fallback, "night.png")).Returns("themes/default/night.png");

            var resolved = new ThemeResolver(repository.Object).Resolve(ThemeSlotKey.ForDayNight(DayPeriod.Night));
            resolved.ThemeId.Should().Be("default");
            resolved.ImagePath.Should().Be("themes/default/night.png");
        }
    }
}
