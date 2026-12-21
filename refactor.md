# WeatherWallpaper refactor map

The repository is organized as a .NET Framework 4.8 multi-project solution. The old `WeatherDesktop` monolith and test project have been removed from the active source tree and solution.

| Source area | New home | Notes |
| --- | --- | --- |
| Domain values and service ports | `src/WeatherWallpaper.Contracts` | Pure .NET Standard contracts; no WinForms or HTTP client implementation. |
| Refresh/location/theme orchestration | `src/WeatherWallpaper.Core` | Includes Day/Night-only behavior, consent order, solar calculation, slot fallback, and cache policy. |
| Weather/location/sun providers, stores, imports, wallpaper adapter | `src/WeatherWallpaper.Infrastructure` | Open-Meteo, NOAA, OpenWeather, Sunrise/Sunset, flat-file ZIP, DPAPI/YAML/cache, safe theme repository/importers. |
| Startup and tray UX | `src/WeatherWallpaper.Desktop` | Thin WinForms composition root, tray menu, location dialog, timer. |
| Tests | `tests/WeatherWallpaper.Tests` | xUnit, Moq, FluentAssertions, Coverlet. |
| `Internal.flatfile` | `src/WeatherWallpaper.Infrastructure/Resources` + `FlatFileLocationProvider` | The bundled ZIP coordinate CSV is used by the new location contract. |
| Former OpenWeather and Sunrise/Sunset providers | `src/WeatherWallpaper.Infrastructure/Providers` | Reimplemented behind `IWeatherProvider` and `ISunWindowProvider`. |
| Former MSWeather provider | Not carried forward as a live service; its legacy Microsoft endpoint is retired. Open-Meteo replaces it for global coverage. |
| `Weather2` | Not present in this checkout | No source or project existed to migrate. |

## Removal decisions

- Removed the old single-assembly application and test project after replacing them with the layered solution.
- Removed typo-named and WinForms-based service contracts, the obsolete weather enum shim, the old `theme.xml`-only theme UI, and duplicated shims.
- No runtime assembly discovery or code loading from themes/plugin folders is supported.
- Legacy `theme.xml` and loose image sets are read only by `LegacyThemeImporter`; new theme archives require `config.yml`.

## Build/test

```powershell
dotnet build Default.sln --configuration Debug
dotnet test tests\WeatherWallpaper.Tests\WeatherWallpaper.Tests.csproj --configuration Debug --settings tests\WeatherWallpaper.Tests\coverlet.runsettings --collect:"XPlat Code Coverage"
```
