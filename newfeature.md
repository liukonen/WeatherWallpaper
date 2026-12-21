# WeatherDesktop follow-up: startup, location, YAML settings, and warnings

This is a handoff for continuing the current work in this repository. **Do not reset, restore, or use stashed changes.** The working tree contains uncommitted refactor and feature work.

## Product requirements

- Target and validate **.NET Framework 4.8**.
- Preserve existing app behavior and startup compatibility where possible. The legacy `WeatherDesktop.MainApp` facade remains.
- On first launch, acquire location in this order:
  1. Windows `GeoCoordinateWatcher` location.
  2. Approximate public-IP lookup over HTTPS.
  3. Prompt for latitude and longitude.
- Add a clear **Settings → Location** submenu with Windows, IP, US ZIP, and manual latitude/longitude options. A selected location must be validated, persisted, and used to reload weather/sunrise providers.
- Store app preferences in a per-user YAML file, importing existing `WeatherDesktop.exe.config` appSettings once. Keep existing DPAPI encryption for sensitive values; ciphertext should migrate unchanged.
- Use xUnit for tests; use Moq when there is a real injectable boundary to mock. Do not fake WinForms dialogs, registry, or P/Invoke just to increase coverage.
- Address build warnings, but retain warnings/suppressions only when needed for compatibility and document the reason.
- Provider registration is an explicit in-code list in `Application/BuiltInProviders.cs`; MEF and runtime discovery of external plugin DLLs are disabled. Do not re-enable `DirectoryCatalog`, `AssemblyCatalog`, or `Assembly.LoadFrom`.

## Current repository state

- Current branch: `v2`.
- Production code has been consolidated into `src/WeatherDesktop/WeatherDesktop.csproj`; `Default.sln` contains the app and `tests/WeatherDesktop.UnitTests`.
- `WeatherDesktop.Shared` and `Internal.flatfile` sources/resources were moved into `src/WeatherDesktop/`; their old project files were removed. `Internal.flatfile` is now composed from the app assembly.
- Startup is `WeatherDesktop.App.Program`; tray implementation is `WeatherDesktop.Presentation.AppShell`. The old `WeatherDesktop.MainApp` type remains as a facade. Legacy wallpaper/icon-style facades remain under `WeatherDesktop.Share`.
- Newtonsoft.Json and RuntimeInformation references were removed. Typed API DTOs use `DataContractJsonSerializer`; Weather.gov responses use the framework JSON parser.
- YamlDotNet **18.1.2** package references have been added to the app and test projects. NuGet’s package metadata provides a `net47` asset compatible with this `net48` app. The Context7 documentation query for YamlDotNet was consulted.
- The local settings path is `%AppData%\WeatherDesktop\settings.yaml`; `AppSettingsHandler` migrates legacy `ConfigurationManager.AppSettings` values on first read. DPAPI remains in `EncryptedAppSettingsHandler`.
- IP lookup uses `https://ipapi.co/json/`, which returns approximate `latitude`/`longitude`; the user explicitly approved using IP lookup as the Windows-location fallback. This sends the public IP to the service. The Location menu labels it approximate.
- `Refactor.md`, `testplan.md`, and `map.md` have been updated. The stale testplan’s MSTest instructions were replaced with xUnit/.NET 4.8 instructions.

## Current edits that need fresh validation

The following work was in progress when this handoff was written:

- `AppShell.EnsureLocation()` now tries Windows → IP → manual entry, persists coordinates, and refuses to continue with null providers. User cancellation exits quietly.
- `SystemLatLong` now validates Windows coordinates and disposes its watcher.
- `LatLongHandler` validates coordinate ranges and serializes coordinates using invariant culture.
- `ZipcodeHandler.GetZip()` handles cancellation and validates five-digit ZIP codes. `LatLongFlatFileLookup` no longer throws when a ZIP is missing.
- A Settings → Location submenu has Windows, IP, ZIP, and manual choices. Successful changes reload providers and refresh the tray display.
- `WebHandler` has a timeout overload; `IpLocationLookup` parses/validates the HTTPS API response.
- YAML store tests and IP parsing tests are present. The last previously confirmed test run was **36 passed** before some of these newest changes; do not assume that count still passes.
- `RunCodeAnalysis` was changed to disable the obsolete FxCop post-build task, but this change has not yet been revalidated. Confirm the final build is warning-free; do not silently disable other checks.

## Next actions

1. Inspect the current diff and finish any incomplete code edits without discarding the working tree.
2. Restore and build the solution:

   ```powershell
   dotnet restore Default.sln
   & "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe" Default.sln /t:Rebuild /p:Configuration=Debug /p:Platform="Any CPU" /verbosity:minimal
   ```

3. Run both xUnit and Visual Studio’s test runner (the installed VSTest does not accept `/InIsolated`):

   ```powershell
   dotnet test tests\WeatherDesktop.UnitTests\WeatherDesktop.UnitTests.csproj --configuration Debug --no-build --collect:"XPlat Code Coverage"
   & "C:\Program Files\Microsoft Visual Studio\18\Community\Common7\IDE\CommonExtensions\Microsoft\TestWindow\vstest.console.exe" tests\WeatherDesktop.UnitTests\bin\Debug\net48\WeatherDesktop.UnitTests.dll /Platform:x86
   ```

4. Add/adjust tests for YAML import, persistence, and escaping using temporary files (never write test data into the user’s real `%AppData%` settings file). Test Windows/IP coordinate parsing without actually calling the network or location device.
5. Fix remaining compiler/FxCop warnings rather than suppressing whole rule sets. Existing compatibility-sensitive fields and intentional fallback catches may need narrowly justified suppressions.
6. Re-run a clean Debug build and both test runners. Report the measured **raw coverage** honestly; 80% was not achieved in the last recorded run (17.94%) and may require additional seams/refactoring.
7. Do not manually launch the tray app unattended if it may show first-run prompts. For interactive smoke testing, verify Windows-location success, IP fallback, ZIP lookup, manual entry, and cancellation on a desktop session.

## API/privacy notes

- IP geolocation is approximate, not address-level. The endpoint is documented by ipapi.co at `https://ipapi.co/api/` and `https://ipapi.co/faq/`.
- Do not query the IP endpoint during periodic weather updates; only use it on initial fallback or explicit user action.
- Existing weather-provider API JSON is distinct from user settings. YAML migration applies to local preferences, not provider response formats.
