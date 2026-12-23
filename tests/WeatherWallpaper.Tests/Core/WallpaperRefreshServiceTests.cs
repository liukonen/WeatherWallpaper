using System;
using System.Collections.Generic;
using FluentAssertions;
using Moq;
using WeatherWallpaper.Contracts.Abstractions;
using WeatherWallpaper.Contracts.Domain;
using WeatherWallpaper.Core.Services;
using WeatherWallpaper.Tests.TestSupport;
using Xunit;

namespace WeatherWallpaper.Tests.Core
{
    public class WallpaperRefreshServiceTests
    {
        private static readonly GeoPoint Location = new GeoPoint(47.6062, -122.3321);

        [Fact]
        public void DayNightOnly_ResolvesPeriodWithoutCallingWeatherProvider()
        {
            var now = new DateTimeOffset(2026, 6, 1, 14, 0, 0, TimeSpan.Zero);
            var settings = new Mock<IAppSettings>();
            settings.Setup(x => x.GetWallpaperMode()).Returns(WallpaperMode.DayNightOnly);
            var weather = new Mock<IWeatherProvider>(MockBehavior.Strict);
            var sun = new Mock<ISunWindowProvider>();
            sun.Setup(x => x.GetSunWindow(Location, now)).Returns(new SunWindow(now.AddHours(-6), now.AddHours(6)));
            var location = new Mock<ILocationConsentService>();
            location.Setup(x => x.GetOrAcquireLocation()).Returns(Location);
            var activeTheme = TestThemes.Theme("default", "Default");
            var themes = new Mock<IThemeRepository>();
            themes.SetupGet(x => x.ActiveTheme).Returns(activeTheme);
            themes.SetupGet(x => x.DefaultTheme).Returns(activeTheme);
            themes.Setup(x => x.GetAssetPath(activeTheme, "day.png")).Returns("default/day.png");
            var changer = new Mock<IWallpaperChanger>();
            var clock = new Mock<IClock>();
            clock.SetupGet(x => x.Now).Returns(now);
            var service = new WallpaperRefreshService(settings.Object, weather.Object, sun.Object, location.Object,
                new ThemeResolver(themes.Object), changer.Object, clock.Object);

            var result = service.Refresh();

            result.Mode.Should().Be(WallpaperMode.DayNightOnly);
            result.Slot.Should().Be(ThemeSlotKey.ForDayNight(DayPeriod.Day));
            result.Weather.Should().BeNull();
            result.ImagePath.Should().Be("default/day.png");
            changer.Verify(x => x.Apply("default/day.png"), Times.Once);
            weather.VerifyNoOtherCalls();
        }

        [Fact]
        public void WeatherMode_ForceRefreshInvalidatesProviderCacheAndUsesTypedWeatherAndPeriodSlot()
        {
            var now = new DateTimeOffset(2026, 6, 1, 23, 0, 0, TimeSpan.Zero);
            var settings = new Mock<IAppSettings>();
            settings.Setup(x => x.GetWallpaperMode()).Returns(WallpaperMode.WeatherAndDayNight);
            var weather = new Mock<IWeatherProvider>();
            var cacheControl = weather.As<IWeatherProviderCacheControl>();
            var snapshot = new WeatherSnapshot(WeatherCondition.Drizzle, now, 11, "Drizzle");
            weather.Setup(x => x.GetCurrent(Location, now)).Returns(snapshot);
            var sun = new Mock<ISunWindowProvider>();
            sun.Setup(x => x.GetSunWindow(Location, now)).Returns(new SunWindow(now.AddHours(-12), now.AddHours(-1)));
            var location = new Mock<ILocationConsentService>();
            location.Setup(x => x.GetOrAcquireLocation()).Returns(Location);
            var activeTheme = TestThemes.Theme("default", "Default");
            var themes = new Mock<IThemeRepository>();
            themes.SetupGet(x => x.ActiveTheme).Returns(activeTheme);
            themes.SetupGet(x => x.DefaultTheme).Returns(activeTheme);
            themes.Setup(x => x.GetAssetPath(activeTheme, "night.png")).Returns("default/night.png");
            var changer = new Mock<IWallpaperChanger>();
            var clock = new Mock<IClock>();
            clock.SetupGet(x => x.Now).Returns(now);
            var service = new WallpaperRefreshService(settings.Object, weather.Object, sun.Object, location.Object,
                new ThemeResolver(themes.Object), changer.Object, clock.Object);

            var result = service.Refresh(forceWeatherRefresh: true);

            result.Slot.Should().Be(ThemeSlotKey.ForWeather(WeatherCondition.Drizzle, DayPeriod.Night));
            result.Weather.Should().Be(snapshot);
            weather.Verify(x => x.GetCurrent(Location, now), Times.Once);
            cacheControl.Verify(x => x.Invalidate(Location), Times.Once);
        }
    }
}
