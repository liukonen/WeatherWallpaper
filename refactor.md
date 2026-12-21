# Refactor Gameplan – WeatherWallpaper (Single Project)

## 1. Overview
Everything lives inside **one** project: `WeatherDesktop.csproj`. No separate DLLs, no multi-project solution layers.  
Instead of project boundaries, use **folders + namespaces** as the layer boundaries:

| Layer | Folder | Namespace prefix |
|-------|--------|------------------|
| **Presentation** | `Presentation/` | `WeatherDesktop.Presentation.*` |
| **Application** | `Application/` | `WeatherDesktop.App.*` |
| **Domain** | `Domain/` | `WeatherDesktop.Domain.*` |
| **Infrastructure** | `Infrastructure/` | `WeatherDesktop.Infrastructure.*` |

Rule: inner layers never reference outer layers.  
- `Presentation` talks to `Application` and `Domain`.  
- `Application` talks to `Domain` and `Infrastructure`.  
- `Domain` talks to nothing.  
- `Infrastructure` talks to `Domain` only.

---

## 2. Current Project Inventory (what exists today)

All of this currently sits inside `src/WeatherDesktop/`, `src/WeatherDesktop.Shared/`, and `src/Internal.flatfile/`. We will collapse them into one `WeatherDesktop.csproj` tree.

**Dead code to delete** (from `map.md`):
- `Plugin Templates/` (entire folder)
- `Solutions/Default.sln` and `Solutions/WeatherDesktop-all.sln`
- `.gitattributes`
- `packages/` folder (NuGet restore instead)

---

## 3. Proposed Folder Structure (inside `src/WeatherDesktop/`)

```
WeatherDesktop.csproj
├─ Program.cs                       # static Main() entry point
├─ AppShell.cs                      # composition root, tray icon, menus
│
├─ Presentation/                    # UI layer
│   ├─ Views/
│   │   ├─ WallpaperChanger.cs
│   │   ├─ IconHandler.cs
│   │   ├─ IconThemeStyle.cs          # enum moved out of IconHandler.cs
│   │   └─ ThemeHandler.cs          # renamed from themeHandler.cs
│   └─ Properties/                  # resources, settings, designer files, manifest
│
├─ Application/                     # business logic & coordination
│   ├─ Services/
│   │   ├─ Internal/
│   │   │   ├─ SystemLatLong.cs
│   │   │   └─ SunRiseSetCalc.cs
│   │   ├─ External/
│   │   │   ├─ OpenWeather/
│   │   │   │   ├─ OpenWeatherMap.cs
│   │   │   │   ├─ OpenWeatherLatLong.cs
│   │   │   │   ├─ OpenWeatherAPISRS.cs
│   │   │   │   └─ OpenWeatherApiBase.cs   # renamed from OpenWEatherAPIBase.cs
│   │   │   │   └─ Objects/                # API-specific DTOs
│   │   │   │       ├─ Clouds.cs
│   │   │   │       ├─ Coord.cs
│   │   │   │       ├─ Main.cs
│   │   │   │       ├─ OpenWeatherMapObject.cs
│   │   │   │       ├─ Sys.cs
│   │   │   │       ├─ Weather.cs
│   │   │   │       └─ Wind.cs
│   │   │   ├─ Gov3/
│   │   │   │   └─ Weather_Gov3.cs
│   │   │   ├─ MSWeather/
│   │   │   │   └─ MSWeather.cs
│   │   │   └─ SunRiseSet/
│   │   │       ├─ SunRiseSet.cs
│   │   │       ├─ SunRiseSetObject.cs
│   │   │       └─ Results.cs
│   │   └─ Mocks/
│   │       ├─ Mock_Weather.cs          # moved from InternalService/
│   │       └─ Mock_SunRiseSet.cs       # moved from InternalService/
│   └─ Models/                        # Application-level DTOs
│       ├─ WeatherResponse.cs           # moved from Interfaces/objects/
│       └─ SunRiseSetResponse.cs        # moved from Interfaces/objects/
│
├─ Domain/                            # pure contracts & domain objects
│   ├─ Contracts/                     # interfaces only
│   │   ├─ ISharedInterface.cs
│   │   ├─ ISharedWeatherinterface.cs
│   │   ├─ ISunRiseSetInterface.cs      # renamed from IsharedSunRiseSetInterface.cs
│   │   ├─ ILatLongInterface.cs
│   │   ├─ IClassName.cs
│   │   └─ ISharedResponse.cs
│   ├─ Shared/                        # domain utilities (no I/O)
│   │   ├─ Extensions.cs                # renamed from Extentions.cs
│   │   ├─ Geography.cs                 # consolidated single copy
│   │   ├─ SharedObjects.cs             # WeatherTypes enum
│   │   ├─ ErrorHandler.cs
│   │   ├─ LatLongHandler.cs
│   │   ├─ ZipcodeHandler.cs
│   │   ├─ InputHandler.cs
│   │   └─ MemCacheHandler.cs
│
└─ Infrastructure/                    # concrete I/O & adapters
    ├─ Services/
    │   ├─ AppSettingsHandler.cs        # renamed from AppSetttingsHandler.cs
    │   ├─ EncryptedAppSettingsHandler.cs
    │   └─ WebHandler.cs                # HTTP calls
    ├─ Data/
    │   ├─ LatLongFlatFileLookup.cs     # moved from Internal.flatfile
    │   └─ ZipRowItem.cs                # moved from Internal.flatfile
    └─ Resources/
        └─ ZipCodeItems.txt             # moved from Internal.flatfile
```

### Duplicate / overlapping files
- **`Geography.cs`** exists twice today (`Share/Geography.cs` and `Internal.flatfile/Objects/Geography.cs`).  
  **Action:** Keep one copy at `Domain/Shared/Geography.cs` and delete the other.
- **`ErrorHandler.cs`** exists twice (`Share/ErrorHandler.cs` and `Shared/ErrorHandler.cs`).  
  **Action:** Keep one copy at `Domain/Shared/ErrorHandler.cs`.

---

## 4. Step-by-Step Execution Plan

### Phase 1 – Prepare
1. **Backup / commit** the current repo state.
2. Keep `WeatherDesktop.csproj` as the single project file.
3. Remove `ProjectReference`s to `WeatherDesktop.Shared` and `Internal.flatfile` from the `.csproj` (we are folding them in).

### Phase 2 – Create Folders
Inside `src/WeatherDesktop/` create:
```
Presentation\Views\
Application\Models\
Application\Services\Internal\
Application\Services\External\OpenWeather\Objects\
Application\Services\External\Gov3\
Application\Services\External\MSWeather\
Application\Services\External\SunRiseSet\
Application\Services\Mocks\
Domain\Contracts\
Domain\Shared\
Infrastructure\Services\
Infrastructure\Data\
Infrastructure\Resources\
```

### Phase 3 – Move Files (exact mapping)

|complete| **Current Path** | **Target Path** | **Rename / Notes** |
|-|------------------|-----------------|--------------------|
|x| `src/WeatherDesktop/MainApp.cs` | `AppShell.cs` + `Program.cs` | Split `Main()` out (see Phase 5). |
|x| `src/WeatherDesktop/Share/WallpaperChanger.cs` | `Presentation/Views/WallpaperChanger.cs` | — |
|x| `src/WeatherDesktop/Share/IconHandler.cs` | `Presentation/Views/IconHandler.cs` | — |
|x| `src/WeatherDesktop/Share/IconHandler.cs` (enum) | `Presentation/Views/IconThemeStyle.cs` | **Extract** `IconThemeStyle` enum into | its own file. |
|x| `src/WeatherDesktop/Share/themeHandler.cs` | `Presentation/Views/ThemeHandler.cs` | **Rename** `themeHandler.cs → ThemeHandler.cs` |
|x| `src/WeatherDesktop/Share/Geography.cs` | `Domain/Shared/Geography.cs` | **Consolidate** with flatfile copy. |
|x| `src/WeatherDesktop/Share/ErrorHandler.cs` | `Domain/Shared/ErrorHandler.cs` | — |
|x| `src/WeatherDesktop/InternalService/Mock_Weather.cs` | `Application/Services/Mocks/Mock_Weather.cs` | — |
|x| `src/WeatherDesktop/InternalService/Mock_SunRiseSet.cs` | `Application/Services/Mocks/Mock_SunRiseSet.cs` | — |
|x| `src/WeatherDesktop/Services/Internal/SystemLatLong.cs` | `Application/Services/Internal/SystemLatLong.cs` | — |
|x| `src/WeatherDesktop/Services/Internal/SunRiseSetCalc.cs` | `Application/Services/Internal/SunRiseSetCalc.cs` | — |
|x| `src/WeatherDesktop/Services/External/Gov3/Weather_Gov3.cs` | `Application/Services/External/Gov3/Weather_Gov3.cs` | — |
|x| `src/WeatherDesktop/Services/External/MSWeather/MSWeather.cs` | `Application/Services/External/MSWeather/MSWeather.cs` | — |
|x| `src/WeatherDesktop/Services/External/OpenWeather/OpenWeatherMap.cs` | `Application/Services/External/OpenWeather/OpenWeatherMap.cs` | — |
|x| `src/WeatherDesktop/Services/External/OpenWeather/OpenWeatherLatLong.cs` | `Application/Services/External/OpenWeather/OpenWeatherLatLong.cs` | — |
|x| `src/WeatherDesktop/Services/External/OpenWeather/OpenWeatherAPISRS.cs` | `Application/Services/External/OpenWeather/OpenWeatherAPISRS.cs` | — |
|x| `src/WeatherDesktop/Services/External/OpenWeather/OpenWEatherAPIBase.cs` | `Application/Services/External/OpenWeather/OpenWeatherApiBase.cs` | **Rename** casing fix. |
|x| `src/WeatherDesktop/Services/External/OpenWeather/Objects/*.cs` | `Application/Services/External/OpenWeather/Objects/*.cs` | Keep all 7 DTOs. |
|x| `src/WeatherDesktop/Services/External/SunRiseSet/SunRiseSet.cs` | `Application/Services/External/SunRiseSet/SunRiseSet.cs` | — |
|x| `src/WeatherDesktop/Services/External/SunRiseSet/SunRiseSetObject.cs` | `Application/Services/External/SunRiseSet/SunRiseSetObject.cs` | — |
|x| `src/WeatherDesktop/Services/External/SunRiseSet/Results.cs` | `Application/Services/External/SunRiseSet/Results.cs` | — |
|x| `src/WeatherDesktop.Shared/Interfaces/IClassName.cs` | `Domain/Contracts/IClassName.cs` | — |
|x| `src/WeatherDesktop.Shared/Interfaces/ILatLongInterface.cs` | `Domain/Contracts/ILatLongInterface.cs` | — |
|x| `src/WeatherDesktop.Shared/Interfaces/ISharedInterface.cs` | `Domain/Contracts/ISharedInterface.cs` | — |
|x| `src/WeatherDesktop.Shared/Interfaces/ISharedResponse.cs` | `Domain/Contracts/ISharedResponse.cs` | — |
|x| `src/WeatherDesktop.Shared/Interfaces/ISharedWeatherinterface.cs` | `Domain/Contracts/ISharedWeatherinterface.cs` | — |
|x| `src/WeatherDesktop.Shared/Interfaces/IsharedSunRiseSetInterface.cs` | `Domain/Contracts/ISunRiseSetInterface.cs` | **Rename** file | + type inside. |
|x| `src/WeatherDesktop.Shared/Interfaces/objects/WeatherResponse.cs` | `Application/Models/WeatherResponse.cs` | Move to DTOs. |
|x| `src/WeatherDesktop.Shared/Interfaces/objects/SunRisesetResponse.cs` | `Application/Models/SunRiseSetResponse.cs` | Move to DTOs. |
|x| `src/WeatherDesktop.Shared/Extentions.cs` | `Domain/Shared/Extensions.cs` | **Rename** typo. |
|x| `src/WeatherDesktop.Shared/Handlers/AppSetttingsHandler.cs` | `Infrastructure/Services/AppSettingsHandler.cs` | **Rename** typo. |
|x| `src/WeatherDesktop.Shared/Handlers/EncryptedAppSettingsHandler.cs` | `Infrastructure/Services/EncryptedAppSettingsHandler.cs` | — |
|x| `src/WeatherDesktop.Shared/Handlers/InputHandler.cs` | `Domain/Shared/InputHandler.cs` | — |
|x| `src/WeatherDesktop.Shared/Handlers/LatLongHandler.cs` | `Domain/Shared/LatLongHandler.cs` | — |
|x| `src/WeatherDesktop.Shared/Handlers/MemCacheHandler.cs` | `Domain/Shared/MemCacheHandler.cs` | — |
|x| `src/WeatherDesktop.Shared/Handlers/WebHandler.cs` | `Infrastructure/Services/WebHandler.cs` | — |
|x| `src/WeatherDesktop.Shared/Handlers/ZipcodeHandler.cs` | `Domain/Shared/ZipcodeHandler.cs` | — |
|x| `src/WeatherDesktop.Shared/Shared/ErrorHandler.cs` | **DELETE** | Duplicate; keep `Share/` version moved to Domain. |
|x| `src/WeatherDesktop.Shared/Shared/SharedObjects.cs` | `Domain/Shared/SharedObjects.cs` | — |
|x| `src/Internal.flatfile/LatLongFlatFileLookup.cs` | `Infrastructure/Data/LatLongFlatFileLookup.cs` | — |
|x| `src/Internal.flatfile/Objects/Geography.cs` | **DELETE** | Use `Domain/Shared/Geography.cs` instead. |
|x| `src/Internal.flatfile/Objects/ZipRowItem.cs` | `Infrastructure/Data/ZipRowItem.cs` | — |
|x| `src/Internal.flatfile/Resources/ZipCodeItems.txt` | `Infrastructure/Resources/ZipCodeItems.txt` | — |

### Phase 4 – Update Namespaces
After moving, update `namespace` declarations inside every `.cs` file to match its new folder:
- `WeatherDesktop.Presentation.Views`
- `WeatherDesktop.App.Services.Internal`
- `WeatherDesktop.App.Services.External.OpenWeather.Objects`
- `WeatherDesktop.Domain.Contracts`
- `WeatherDesktop.Domain.Shared`
- `WeatherDesktop.Infrastructure.Services`
- `WeatherDesktop.Infrastructure.Data`

### Phase 5 – Split `MainApp.cs`
Split the single `MainApp.cs` into:
- **`Program.cs`** – `static void Main()` only (mutex, single-instance, `Application.Run(new AppShell())`).
- **`AppShell.cs`** – tray icon, built-in provider registry usage, menu, update loop, IDisposable.

This keeps the entry point separate from UI shell logic (MVP-style separation).

### Phase 6 – Remove 3rd Party DLLs
1. Remove `Newtonsoft.Json` reference from `WeatherDesktop.csproj`.
2. Remove `System.Runtime.InteropServices.RuntimeInformation` hint path (it is built into .NET 4.8).
3. Replace any `Newtonsoft.Json` / `JsonConvert` usage with .NET Framework serializers or manual parsing (do not add an app-side NuGet dependency).
4. Keep only the required framework references (`System`, `System.Drawing`, `System.Windows.Forms`, `System.Runtime.Caching`, etc.).

### Phase 7 – Delete Dead Code
- Delete folders: `Plugin Templates/`, `Solutions/`.
- Delete file: `.gitattributes`.
- Delete folder: `packages/` (add to `.gitignore`).
- Remove duplicate `Geography.cs` from `Internal.flatfile/Objects/`.
- Remove duplicate `ErrorHandler.cs` from `WeatherDesktop.Shared/Shared/`.
- Remove `[Obsolete]` members once no callers reference them.

### Phase 8 – Validation Checklist
- [x] Debug solution builds with zero errors.
- [ ] Interactive tray/menu/wallpaper smoke test (requires a desktop session).
- [x] Production sources were moved into the app project; no shared/flatfile project references remain.
- [x] The app project compiles all production C# source using its legacy MSBuild wildcard item.
- [x] `WeatherDesktop.Shared` and `Internal.flatfile` projects were removed from the solution and source tree.

---

## 5. Files That **Must Be Renamed**

| Current Path | New Path | Also rename inside? |
|--------------|----------|---------------------|
| `Share/themeHandler.cs` | `Presentation/Views/ThemeHandler.cs` | Yes, class name too |
| `WeatherDesktop.Shared/Extentions.cs` | `Domain/Shared/Extensions.cs` | Yes |
| `WeatherDesktop.Shared/Handlers/AppSetttingsHandler.cs` | `Infrastructure/Services/AppSettingsHandler.cs` | Yes |
| `WeatherDesktop.Shared/Interfaces/IsharedSunRiseSetInterface.cs` | `Domain/Contracts/ISunRiseSetInterface.cs` | Yes, interface name too |
| `Services/External/OpenWeather/OpenWEatherAPIBase.cs` | `Application/Services/External/OpenWeather/OpenWeatherApiBase.cs` | Yes |

---

## 6. Files That **Must Be Split**

| Original | New Files | Reason |
|----------|-----------|--------|
| `MainApp.cs` | `Program.cs` + `AppShell.cs` | Separate entry point from UI composition (MVP pattern). |

---

## 7. Final Notes
- Do **one phase at a time** and commit after each phase.
- Use **“Move to Folder”** in Visual Studio (or `git mv`) so history is preserved.
- Namespaces are your project boundaries now — enforce them by convention since there are no separate DLLs to enforce them mechanically.
- Keep built-in providers in the explicit `Application/BuiltInProviders.cs` registry. Per the user's explicit instruction, do **not** scan `Plugins` or other directories for external DLLs.

## Execution Record

- Folded shared contracts/helpers, app service providers, flat-file data, and their resources into `src/WeatherDesktop/`.
- Split startup into `Program.cs` and the presentation `AppShell.cs`; retained the original `WeatherDesktop.MainApp` facade.
- Kept compatibility facades for the original wallpaper API and icon-style enum.
- Preserved both legacy error-handler operations while consolidating the duplicate implementations.
- Kept generated app `Properties` resources in their existing namespace/location to avoid breaking resource lookup; shared strings and flat-file resources were merged into the application assembly.
- Retained obsolete `SharedObjects` compatibility helpers rather than deleting public source APIs.
- Removed Newtonsoft.Json and the RuntimeInformation package reference. Weather.gov JSON is parsed by the framework serializer; typed weather/sunrise DTOs use `DataContractJsonSerializer`.
- MEF has been removed. Built-in providers are created from the explicit registry; external DLL discovery remains disabled.
- Debug build passed. The xUnit test plan currently passes 36 tests; raw line coverage is 17.94%, below the 80% aspiration.
- Test project remains separate from the single production app project and targets .NET Framework 4.8.
