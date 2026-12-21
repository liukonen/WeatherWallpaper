# WeatherDesktop Test Plan — execution status

## Current status

| Item | Result |
|---|---|
| Production target | .NET Framework 4.8 |
| Test framework | xUnit 2 (`WeatherDesktop.UnitTests`) |
| Test run | 36 passed, 0 failed, 0 skipped |
| Raw line coverage | 17.94% (336 / 1,872 lines) |
| Raw branch coverage | 17.27% (80 / 463 branches) |
| 80% overall goal | Not reached |

The previous MSTest instructions and `WeatherDesktop.Tests` paths in the old version of this file were stale. The current test project is `tests/WeatherDesktop.UnitTests/` and is included in `Default.sln`.

## Build and run on .NET Framework 4.8

Run these from the repository root in PowerShell. Restore the xUnit/test-runner packages, build the solution with Visual Studio MSBuild, then run the test assembly:

```powershell
dotnet restore "tests\WeatherDesktop.UnitTests\WeatherDesktop.UnitTests.csproj"
& "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe" "Default.sln" /t:Build /p:Configuration=Debug /p:Platform="Any CPU" /verbosity:minimal
& "C:\Program Files\Microsoft Visual Studio\18\Community\Common7\IDE\CommonExtensions\Microsoft\TestWindow\vstest.console.exe" "tests\WeatherDesktop.UnitTests\bin\Debug\net48\WeatherDesktop.UnitTests.dll" /Platform:x86
```

`/InIsolated` from the older plan is not accepted by the installed VSTest 18.13 runner. The command above was run successfully: 36 passed, 0 failed.

To produce Cobertura coverage:

```powershell
dotnet test "tests\WeatherDesktop.UnitTests\WeatherDesktop.UnitTests.csproj" --configuration Debug --no-build --collect:"XPlat Code Coverage"
```

The report is written under `tests/WeatherDesktop.UnitTests/TestResults/`.

## Tests currently included

- `CompatibilityTests`: legacy `MainApp` API, separate STA entry point, executable icon.
- `WeatherIconTests`: all weather types, day/night, and icon themes load from embedded resources.
- `ExtensionsTests`: conversions, formatting, time comparisons, range updates, and dictionary updates.
- `ModelTests`: weather and sunrise/sunset DTO fields and weather enum values.
- `InfrastructureTests`: geography, flat-file row parsing, malformed URLs, safe missing-setting reads, icon-mode logic, and theme menu construction without opening dialogs.
- `CacheTests`: singleton and cache reads/writes.
- `JsonHandlerTests`: .NET Framework JSON decoding for OpenWeather/sunrise DTOs and Weather.gov-style nested object data.

## Coverage detail and limitations

- `Domain.Shared.Extensions`: 100% line and branch coverage.
- `Infrastructure.Services.JsonHandler`: 93.93% line coverage in the measured run.
- `Presentation.Views.Wallpaper`: 74.35% line coverage; registry and `SystemParametersInfo` wallpaper mutation remain untested.
- The monolithic tray shell, live weather providers, modal input/file dialogs, config writes, DPAPI writes, and EventLog paths are not covered by this focused pass.

The suite deliberately does not fake OS/UI calls. A previous attempt to exercise configuration/DPAPI writes could block in a modal Windows dialog, so the tests use read-only missing-key paths and avoid those writes. Moq is not currently used: there are no injected collaborators around the remaining UI, network, or OS operations, and mocking interfaces without exercising production behavior would add little value. Add Moq once those seams are introduced.

The 80% aspiration is therefore **not met for raw production coverage**. Reaching it requires additional seams/tests (provider injection, settings abstraction, and isolated wallpaper/UI boundaries) or an explicitly scoped coverage gate; this report does not exclude production files to inflate the percentage.
