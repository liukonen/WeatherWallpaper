# Potential bugs audit status

The original list contained duplicate entries (8/12, 9/13, 10/16, and 6/14) and several mitigations that were incomplete. The current status is below.

| Original item(s) | Status |
| --- | --- |
| 1, 5, 10, 11, 16 — retired MSN Weather provider, forecast behavior, sky codes, nullable warnings | Removed the retired provider from the selectable catalog and removed its adapter. Existing `msweather` settings migrate to Open-Meteo. |
| 2, 4, 8, 12 — missing icon fallback, dark icon packaging, popup bitmap lifetime | Fallbacks and packaged icon content remain; popup bitmaps are disposed with the form. |
| 3 — forecast popup day limit, scrolling, and invisible rows | Popup remains scrollable; forecast rows now keep a nonzero width in the flow layout. All selectable providers supply up to three daily rows with weather, high, and low. Open-Meteo requests three days, while OpenWeather and NOAA daily periods are grouped and limited to three days. |
| 6, 7, 14, 15 — forecast grouping and time zones | OpenWeather and Open-Meteo dates use provider/location offsets rather than the PC time zone. NOAA timestamps retain their supplied offset. Open-Meteo's API uses the request-time offset for forecast boundaries, as documented by that service. |
| 9, 13 — icon cache growth/disposal | Cache remains bounded and now disposes icons when evicting them, as well as at application shutdown. |
| Additional — wallpaper snapshot disk growth | Fixed: the wallpaper snapshot directory is capped at 32 files while preserving the active wallpaper snapshot. |
| Additional — release pipeline used a temporary certificate, skipped signing on missing tools, and pinned an SDK path | Fixed for the current Store route: the tag workflow builds an unsigned Store MSIX, resolves MakeAppx dynamically, and no longer creates or exports a certificate or MSI. Microsoft signs the package after Store certification. |
| Additional — solar scheduling used the PC time-zone offset for remote coordinates | Fixed: solar windows use the location's mean-solar offset, and a regression test verifies that the result is independent of the PC offset. |
| Additional — frequent automatic weather requests | Fixed: current conditions and forecasts cache for 30 minutes by default. NOAA response cache headers are honored up to a one-hour maximum; `Refresh Now` explicitly invalidates both entries. |

## Known distribution limitations

- Open-Meteo and OpenWeather return a request-time/location offset that may not reflect a daylight-saving transition later in a forecast. NOAA periods carry their own offsets.
- The current Store workflow requires Partner Center identity values and a manual Partner Center submission/certification. Store installation, upgrade, and uninstall have not been tested on a clean VM.
- The separate MSI build script produces an unsigned MSI; it is not part of the Store workflow and must not be directly distributed as a trusted installer.

## Remaining release setup

- For the current Microsoft Store workflow, configure the package identity and publisher values from Partner Center. The Store signs the package for customers after certification; SignPath is not required for this route.
- Direct GitHub distribution is disabled for now. If it is restored, complete the SignPath Foundation application and configure its signing policy, publisher subject, repository variables, and API-token secret before publishing signed packages.
- `installer/build-installer.ps1` still produces an unsigned MSI. It is not part of the Store workflow and must not be distributed directly until a trusted signing plan is configured.
- Exercise MSIX installation, startup, upgrade, and uninstall on a clean Windows VM after the Store identity or SignPath signing setup is configured.

## Test limitations

Automated tests cover core and infrastructure behavior. WinForms interaction, tray behavior, Windows geolocation, actual wallpaper changes, package installation, and Store certification still require Windows integration/manual verification.
