# WeatherWallpaper architecture and V1-to-V2 map

This document describes the current V2 source tree and maps the legacy V1 layout to its replacement. The `v2` branch is still development work; the repository has dated V1 tags through `v20220707`, but no V2 release tag yet.

## V1 to V2 project map

| V1 area | V2 location or replacement | What changed |
| --- | --- | --- |
| `WeatherDesktop/` and later `src/WeatherDesktop/` | `src/WeatherWallpaper.Desktop` | The WinForms tray app remains the user interface, while startup/composition, dialogs, and presentation are separated from domain and provider code. |
| `WeatherDesktop.Shared/`, shared interfaces, and shared handlers | `src/WeatherWallpaper.Contracts`, `src/WeatherWallpaper.Core`, and `src/WeatherWallpaper.Infrastructure` | Contracts and domain values are separated from orchestration and I/O implementations. |
| `Plugins/`, `Solutions/`, and `Plugin Templates/` | `src/WeatherWallpaper.Desktop/CompositionRoot.cs` and `src/WeatherWallpaper.Infrastructure/Providers` | V2 uses a compile-time built-in provider catalog. It does not discover or load third-party plugin assemblies at runtime; adding a provider requires implementing the contract and wiring it into the app. |
| V1 blacklist hours/weekdays | No equivalent setting in the current V2 tree | V2 currently refreshes on a fixed five-minute timer; the old schedule-exclusion controls did not carry forward. |
| V1 weather integrations (Weather.gov, OpenWeather, MSWeather, Yahoo, and mocks) | `src/WeatherWallpaper.Infrastructure/Providers` | V2 includes Weather.gov/NOAA, OpenWeather, and Open-Meteo. Open-Meteo is the global default; the retired MSWeather endpoint and Yahoo integration are not carried forward. |
| V1 sunrise/sunset service and calculation code | `src/WeatherWallpaper.Core/Services/SolarCalculator.cs` | The current composition uses a local solar calculator for day/night decisions rather than relying on a remote sunrise/sunset service. |
| `Plugins/Internal.flatfile` and V1 location services | `src/WeatherWallpaper.Infrastructure/Locations` and `src/WeatherWallpaper.Infrastructure/Resources` | Location sources include Windows geolocation, consent-gated IP geolocation, and bundled U.S. ZIP-code coordinates; users can also enter coordinates in the desktop dialog. |
| V1 settings, encrypted settings, web, and cache handlers | `src/WeatherWallpaper.Infrastructure/Services` | Settings are stored as YAML, secrets are protected with DPAPI, HTTP/cache metadata is handled in infrastructure, and the core uses provider/cache contracts. |
| V1 `themeHandler` and theme files | `src/WeatherWallpaper.Infrastructure/Themes`, `docs/themes`, and `images/default-theme` | V2 uses typed theme manifests (`config.yml`), a repository/catalog, image validation, ZIP import/export, and a legacy importer for V1 `theme.xml` or loose-image themes. Imported themes are data-only. |
| `tests/WeatherDesktop.UnitTests` and earlier test projects | `tests/WeatherWallpaper.Tests` | The V2 test project covers core behavior, provider mapping, desktop composition, settings/cache services, and safe theme import/export. |

## V2 projects

| Project | Responsibility |
| --- | --- |
| `src/WeatherWallpaper.Contracts` | .NET Standard domain types and service/provider interfaces; no WinForms or infrastructure implementations. |
| `src/WeatherWallpaper.Core` | Refresh orchestration, location-consent policy, solar calculations, theme resolution, and weather caching. |
| `src/WeatherWallpaper.Infrastructure` | HTTP and weather providers, location providers, YAML/DPAPI settings, cache adapters, theme storage/import/export, and the Win32 wallpaper adapter. |
| `src/WeatherWallpaper.Desktop` | WinForms entry point and composition root, tray/menu, location and forecast dialogs, and refresh timer. |
| `tests/WeatherWallpaper.Tests` | xUnit tests with Moq and FluentAssertions; Coverlet collection settings are in `coverlet.runsettings`. |

The provider catalog is explicit in `src/WeatherWallpaper.Desktop/CompositionRoot.cs`. There is no runtime plugin discovery, assembly scanning, or code loading from theme archives.

## Runtime flow

1. `MainApp` reads user settings and the active theme from `FileSystemThemeRepository`.
2. A refresh obtains a location through `LocationConsentService`, then determines the day/night period using the local solar calculator.
3. In `DayNightOnly` mode, the refresh resolves a day/night theme slot without calling a weather provider.
4. In weather mode, the selected provider returns current conditions and forecast data; the result is mapped to a typed weather/day/night slot.
5. `ThemeResolver` applies the active theme's fallback rules and then the default theme. `Win32WallpaperChanger` validates and snapshots the selected image before applying it through the Windows API.

The desktop app exposes provider, theme, location, temperature-unit, and wallpaper-image choices through the tray UI. It shows current conditions in the tray and a forecast dialog on tray-icon double-click.

## Theme storage and safety

Installed themes live under `%LOCALAPPDATA%\WeatherWallpaper\Themes`. The built-in `default` theme and imported themes share this catalog. New theme ZIPs require one root `config.yml` and allowlisted image assets. Importers validate paths, formats, entry counts, and size limits before installing content; archives cannot supply executable code. V1 `theme.xml` archives and loose-image directories are supported only through `LegacyThemeImporter`, which converts them to the V2 manifest format.

## Build and test

```powershell
dotnet build Default.sln --configuration Debug
dotnet test tests\WeatherWallpaper.Tests\WeatherWallpaper.Tests.csproj --configuration Debug
```

Windows installer packaging and release instructions are in `installer/` and `docs/releasing.md`. The current release workflow builds an MSI and publishes a SHA-256 checksum; the MSI is unsigned. MSIX assets are present but are not part of that release workflow.
