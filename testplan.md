# Test plan

## Automated checks

- Contracts: value validation/equality, typed slots, theme manifests.
- Core: day/night-only skips weather entirely, weather-mode orchestration, theme fallback, location consent, solar and cache behavior.
- Infrastructure: Open-Meteo WMO and OpenWeather mapping, NOAA point-URL usage/non-personal User-Agent, DPAPI/YAML persistence, legacy settings migration, ZIP Slip/script/extension/count/size validation, `config.yml` validation, legacy XML/loose-image conversion, and default-theme hot swap/unload.
- Provider timestamps and daily forecast mapping preserve provider/location offsets; Open-Meteo `weather_code` and NOAA 12-hour day/night forecast mapping are covered.
- Wallpaper snapshot pruning preserves the active file and bounds retained snapshots.
- CI runs the solution build, tests with coverage, and a MakeAppx manifest/package validation on Windows for pull requests and branch pushes.
- Desktop/Win32 glue is excluded from code coverage; system geolocation and real OS wallpaper changes require an interactive Windows test.

## Commands

```powershell
dotnet restore Default.sln
dotnet build Default.sln --configuration Debug
dotnet test tests\WeatherWallpaper.Tests\WeatherWallpaper.Tests.csproj --configuration Debug --settings tests\WeatherWallpaper.Tests\coverlet.runsettings --collect:"XPlat Code Coverage"
& "C:\Program Files\Microsoft Visual Studio\18\Community\Common7\IDE\CommonExtensions\Microsoft\TestWindow\vstest.console.exe" tests\WeatherWallpaper.Tests\bin\Debug\net48\WeatherWallpaper.Tests.dll /Platform:x86
```

Review `coverage.cobertura.xml` under `tests/WeatherWallpaper.Tests/TestResults/`; report the measured numbers, not the target.

## Manual verification checklist

- Verify the application source and project files contain no composition-framework APIs or attributes (search `*.cs`, `*.csproj`, and `*.sln`).
- Confirm no personal email is embedded: `rg -n -i "[A-Z0-9._%+-]+@[A-Z0-9.-]+\.[A-Z]{2,}" .`.
- Confirm Contracts/Core have no UI or HTTP implementation dependencies: `rg -n "System.Windows.Forms|HttpClient" src/WeatherWallpaper.Contracts src/WeatherWallpaper.Core`.
- Confirm `cs.ExternalService.template.csproj` and plugin-discovery folders are absent.
- Confirm all working-tree edits remain unstaged: `git diff --cached --quiet` followed by `git status --short`.
- On an interactive desktop only: test consented Windows/IP/manual/ZIP location, tray mode switching, import/export/unload themes, Day/Night-only without weather traffic, and the staged wallpaper swap.
