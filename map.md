# WeatherWallpaper architecture map

## Projects

| Project | Responsibility |
| --- | --- |
| `src/WeatherWallpaper.Contracts` | Pure domain models and ports. No WinForms, `HttpClient`, or infrastructure dependencies. |
| `src/WeatherWallpaper.Core` | `WallpaperRefreshService`, location consent, solar calculation, theme resolution, and weather cache policy. |
| `src/WeatherWallpaper.Infrastructure` | HTTP providers and wire mappers, YAML/DPAPI/cache adapters, theme repositories/importers, flat-file locations, and staged Win32 wallpaper changes. |
| `src/WeatherWallpaper.Desktop` | WinForms entry point, explicit composition root, tray/menu, timers, and location prompt. |
| `tests/WeatherWallpaper.Tests` | xUnit + Moq + FluentAssertions tests and Coverlet collection. |

The solution has no discovery framework, import/export attributes, plugin scans, or assembly loads. The compile-time provider composition is in `src/WeatherWallpaper.Desktop/CompositionRoot.cs`.

## Runtime flow

1. `MainApp` obtains an immutable `ThemeCatalog` from `FileSystemThemeRepository`.
2. `WallpaperRefreshService` reads `WallpaperMode`, obtains a consented location, and asks the solar provider for a `SunWindow`.
3. In `DayNightOnly`, it resolves only a typed day/night slot and does **not** call `IWeatherProvider`.
4. In `WeatherAndDayNight`, it maps the provider result to a typed weather/day/night slot.
5. `ThemeResolver` follows the active theme's fallback rules, then the `default` theme. `Win32WallpaperChanger` copies the selected file to a snapshot path before calling `SystemParametersInfo`.

## Theme storage

Themes share `%LocalAppData%\WeatherWallpaper\Themes`: `default` and imported `<theme-id>` directories sit together. New ZIP themes require root-level `config.yml`; only allowlisted images can be extracted. `LegacyThemeImporter` converts `theme.xml` and loose image sets to the same installed `config.yml` format. Themes are data-only; script and assembly entries are rejected.

## Verification

```powershell
dotnet build Default.sln --configuration Debug
dotnet test tests\WeatherWallpaper.Tests\WeatherWallpaper.Tests.csproj --configuration Debug --settings tests\WeatherWallpaper.Tests\coverlet.runsettings --collect:"XPlat Code Coverage"
& "C:\Program Files\Microsoft Visual Studio\18\Community\Common7\IDE\CommonExtensions\Microsoft\TestWindow\vstest.console.exe" tests\WeatherWallpaper.Tests\bin\Debug\net48\WeatherWallpaper.Tests.dll /Platform:x86
```
