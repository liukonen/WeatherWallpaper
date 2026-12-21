# WeatherWallpaper Architecture Map

## Current solution

`Default.sln` contains two projects: the .NET Framework 4.8 WinForms app and its xUnit test project. All production source is compiled into `WeatherDesktop.exe`; `WeatherDesktop.Shared` and `Internal.flatfile` are no longer projects or runtime dependencies.

| Project | Purpose |
|---|---|
| `src/WeatherDesktop/WeatherDesktop.csproj` | Single production application project, targeting .NET Framework 4.8 |
| `tests/WeatherDesktop.UnitTests/WeatherDesktop.UnitTests.csproj` | xUnit tests and Coverlet coverage |

## Production layers

| Layer | Folder | Namespace |
|---|---|---|
| Presentation | `src/WeatherDesktop/Presentation/Views/` | `WeatherDesktop.Presentation.Views` |
| Application | `src/WeatherDesktop/Application/` | `WeatherDesktop.App.*` |
| Domain | `src/WeatherDesktop/Domain/` | `WeatherDesktop.Domain.*` |
| Infrastructure | `src/WeatherDesktop/Infrastructure/` | `WeatherDesktop.Infrastructure.*` |
| Entry point | `src/WeatherDesktop/Program.cs` | `WeatherDesktop.App` |

`AppShell.cs` owns the tray application. `MainApp.cs` remains as a compatibility facade for the former public entry/API. `Share/Wallpaper.cs` and `Share/IconThemeStyle.cs` retain the legacy public names while forwarding/preserving the new presentation implementations.

Service contracts live in `Domain/Contracts`; the flat-file lookup, DTOs, settings handlers, shared helpers, service providers, and their resources have been folded into the application project. Built-in providers are explicitly registered in `Application/BuiltInProviders.cs`; MEF contracts and discovery have been removed. The duplicate Geography definitions were consolidated. The two distinct ErrorHandler APIs were merged, retaining `Send`, `LogException`, and `AbsouluteException`.

## Provider and dependency behavior

Weather, sunrise/sunset, and location provider choices are created from the explicit built-in registry. Runtime assembly scanning and external plugin DLL loading are **disabled**. The legacy MSN Weather implementation is not registered because its API was retired.

Newtonsoft.Json was removed. Production JSON handling now uses .NET Framework serialization APIs. No production project reference remains to `WeatherDesktop.Shared` or `Internal.flatfile`.

## Tests

Test sources are under `tests/WeatherDesktop.UnitTests/`. Run the suite after building the solution:

```powershell
dotnet test tests/WeatherDesktop.UnitTests/WeatherDesktop.UnitTests.csproj --configuration Debug --no-build --collect:"XPlat Code Coverage"
```

Latest run: **36 passed, 0 failed, 0 skipped**. Raw line coverage is **17.94% (336/1,872)**; selected deterministic utilities are fully or highly covered, while the full 80% target remains open pending deeper seams for UI, configuration/DPAPI, network, and operating-system code.
