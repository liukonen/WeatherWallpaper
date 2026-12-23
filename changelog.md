# Changelog

## [Unreleased] — V2

- Replaced the V1 WinForms monolith with Contracts, Core, Infrastructure, and Desktop projects.
- Expanded `.gitignore` coverage for nested build and test artifacts.
- Replaced runtime plugin loading with an explicit built-in provider catalog: Open-Meteo, Weather.gov/NOAA, and OpenWeather. MSWeather and Yahoo are no longer included.
- Added YAML settings with DPAPI-protected secrets, location choices (Windows, IP, U.S. ZIP, or manual coordinates), and local day/night calculation.
- Added safe `config.yml` themes with ZIP import/export, legacy V1 theme import, image validation, and fallback handling.
- Improved the tray experience with weather icons, current temperature, temperature-unit selection, and a three-day forecast popup.
- Improved location-error handling and shows the IP-derived city when the location service provides it.
- Added single-instance startup, wallpaper snapshots, Windows MSI packaging, CI/release workflows, and SHA-256 checksums. The MSI is unsigned; MSIX is not part of the current release workflow.
- V1 blacklist-hour/day scheduling has not carried forward; V2 currently refreshes every five minutes.
- **Verification:** `dotnet test tests/WeatherWallpaper.Tests/WeatherWallpaper.Tests.csproj --no-restore` — 129 passed, 0 failed.

## V1 — historical notes

V1 used a single WinForms application, shared libraries, and separately built weather/location plugins. Its final dated release tag is `v20220707`.

### V1 milestones

- **2017:** Beta release; added weather providers, Weather.gov, weather-specific icons, themes, and the plugin/provider interface model (`acf16ac`, `0ce23c4`, `edf507d`).
- **2018:** Moved external APIs into separate solutions and released the internal sunrise/sunset service (`7d04832`, `9422f78`).
- **2019:** Introduced the V3 forecasting application (`d4f5d1a`).
- **2022:** Updated to .NET Framework 4.8; upgraded dependencies; rewrote weather providers; and introduced a .NET Standard shared backend (`ab5aa1f`, `7b680cb`, `3166d82`).

### Pull requests merged to `main`

- **2018-11-25 — V1 release (`2018.11.25`):** external API solutions and the internal sunrise/sunset service were included in the release (`7d04832`, `9422f78`).
- **2022-07-04 — PR #13, “Internalize stable services”:** moved stable services in-process, updated the shared backend and weather providers, and removed SharpRaven.
- **2022-07-05 — PR #14, “More cleanup”:** moved UI text into resources and added shared application-settings properties.
- **2022-07-06 — PR #15, “More cleanup”:** separated the flat-file location lookup and cleaned up release/build metadata.
- **2022-07-07 — PR #16, “Dark and light icons”:** added dark/light weather icon support and related cleanup. This is the `v20220707` release tag.

### Later commits on the V1 `main` line

- **2023-06-25:** README update (`ddd4148`).
- **2024-05-31:** removed the old NOAA API implementation (`2f25c22`).
- **2026-05-03:** README/features update and V1 branch tip (`3f76396`); V2 development later branched from this commit.
