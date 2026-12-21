# WeatherWallpaper update handoff

## Current architecture

- .NET Framework 4.8; solution projects are Contracts, Core, Infrastructure, Desktop, and `tests/WeatherWallpaper.Tests`.
- Runtime service discovery and external plugin loading are removed. Built-in services are wired explicitly in `src/WeatherWallpaper.Desktop/CompositionRoot.cs`.
- Open-Meteo is the global default; Weather.gov/NOAA uses returned point-specific forecast URLs; OpenWeather requires a configured key.
- `WallpaperMode.DayNightOnly` resolves a typed day/night slot and does not call a weather provider.
- Themes live together in `%LocalAppData%\WeatherWallpaper\Themes`, with a seeded `default` theme. New theme ZIPs require root `config.yml`; legacy imports are converted to that schema.
- Sensitive configuration is protected with DPAPI. NOAA uses a non-personal project URL User-Agent.

## Local verification commands

```powershell
dotnet build Default.sln --configuration Debug
dotnet test tests\WeatherWallpaper.Tests\WeatherWallpaper.Tests.csproj --configuration Debug --settings tests\WeatherWallpaper.Tests\coverlet.runsettings --collect:"XPlat Code Coverage"
& "C:\Program Files\Microsoft Visual Studio\18\Community\Common7\IDE\CommonExtensions\Microsoft\TestWindow\vstest.console.exe" tests\WeatherWallpaper.Tests\bin\Debug\net48\WeatherWallpaper.Tests.dll /Platform:x86
```

Do not launch the tray application unattended: first-run location consent and the wallpaper adapter are interactive/system-level operations.
