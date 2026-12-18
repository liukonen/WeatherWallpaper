# WeatherWallpaper Architecture Map

## Current Solution Structure (Default.sln)

Default.sln is the active working project. All other solution/template files are dead code.

---

### 1. PROJECTS INCLUDED IN Default.sln (USED)

| File | Project | Status | Purpose |
|------|---------|--------|---------|
| `Default.sln` | Root solution | **USED** | Active working solution |
| `src\WeatherDesktop\WeatherDesktop.csproj` | WeatherDesktop | **USED** | Main WinForms application (.NET 4.8). UI layer, tray icon, menu, wallpaper management. Depends on WeatherDesktop.Shared + Internal.flatfile |
| `src\WeatherDesktop.Shared\WeatherDesktop.Shared.csproj` | WeatherDesktop.Shared | **USED** | Core shared library (.NET 4.8). Handlers, Interfaces, Extensions, SharedObjects, ErrorHandler |
| `src\Internal.flatfile\Internal.flatfile.csproj` | Internal.flatfile | **USED** | Internal data plugin (.NET 4.8). Flat-file lat/long lookup from zipcode |

---

### 2. WEATHERDESKTOP PROJECT FILES (USED â€” compiled into WeatherDesktop.csproj)

#### Entry point & core
| File | Status | Purpose |
|------|--------|---------|
| `src\WeatherDesktop\MainApp.cs` | **USED** | Application entry point (`Main()`), MEF composition, tray icon, menu, update loop |
| `src\WeatherDesktop\GlobalSuppressions.cs` | **USED** | Code analysis suppression messages |

#### Services (MEF plugins)
| File | Status | Purpose |
|------|--------|---------|
| `src\WeatherDesktop\Services\Internal\SystemLatLong.cs` | **USED** | Lat/long provider (`[Export] SystemLatLong`) |
| `src\WeatherDesktop\Services\Internal\SunRiseSetCalc.cs` | **USED** | Internal sunrise/sunset calc (`[Export] InternalSunRiseSet`) |
| `src\WeatherDesktop\Services\External\MSWeather\MSWeather.cs` | **USED** | MS Weather service (`[Export] MSWeather`) |
| `src\WeatherDesktop\Services\External\Gov3\Weather_Gov3.cs` | **USED** | Weather.gov service (`[Export] GovWeather3`) |
| `src\WeatherDesktop\Services\External\SunRiseSet\SunRiseSet.cs` | **USED** | External sunrise/sunset service (`[Export] ExternalSunRiseSet`) |
| `src\WeatherDesktop\Services\External\SunRiseSet\SunRiseSetObject.cs` | **USED** | SunRiseSet deserialization target |
| `src\WeatherDesktop\Services\External\SunRiseSet\Results.cs` | **USED** | API results DTO |
| `src\WeatherDesktop\Services\External\OpenWeather\OpenWeatherMap.cs` | **USED** | OpenWeather weather service (`[Export] OpenWeatherMap`) |
| `src\WeatherDesktop\Services\External\OpenWeather\OpenWeatherLatLong.cs` | **USED** | OpenWeather lat/long (`[Export] OpenWeatherLatLong`) |
| `src\WeatherDesktop\Services\External\OpenWeather\OpenWeatherAPISRS.cs` | **USED** | OpenWeather sunrise/sunset (`[Export] OpenWeatherAPISRS`) |
| `src\WeatherDesktop\Services\External\OpenWeather\OpenWEatherAPIBase.cs` | **USED** | OpenWeather base API class |
| `src\WeatherDesktop\Services\External\OpenWeather\Objects\Clouds.cs` | **USED** | OpenWeather DTO |
| `src\WeatherDesktop\Services\External\OpenWeather\Objects\Coord.cs` | **USED** | OpenWeather DTO |
| `src\WeatherDesktop\Services\External\OpenWeather\Objects\Main.cs` | **USED** | OpenWeather DTO |
| `src\WeatherDesktop\Services\External\OpenWeather\Objects\OpenWeatherMapObject.cs` | **USED** | OpenWeather DTO |
| `src\WeatherDesktop\Services\External\OpenWeather\Objects\Sys.cs` | **USED** | OpenWeather DTO |
| `src\WeatherDesktop\Services\External\OpenWeather\Objects\Weather.cs` | **USED** | OpenWeather DTO |
| `src\WeatherDesktop\Services\External\OpenWeather\Objects\Wind.cs` | **USED** | OpenWeather DTO |

#### Share (UI/shell helpers)
| File | Status | Purpose |
|------|--------|---------|
| `src\WeatherDesktop\Share\WallpaperChanger.cs` | **USED** | Set desktop wallpaper + weather icon lookup |
| `src\WeatherDesktop\Share\IconHandler.cs` | **USED** | Icon theme style handler |
| `src\WeatherDesktop\Share\themeHandler.cs` | **USED** | Theme management |
| `src\WeatherDesktop\Share\Geography.cs` | **USED** | Lat/long data object |
| `src\WeatherDesktop\Share\ErrorHandler.cs` | **USED** | Centralized logging |

#### Properties (generated + settings)
| File | Status | Purpose |
|------|--------|---------|
| `src\WeatherDesktop\Properties\AssemblyInfo.cs` | **USED** | Assembly metadata |
| `src\WeatherDesktop\Properties\Resources.Designer.cs` | **USED** | Generated resources |
| `src\WeatherDesktop\Properties\Resources.resx` | **USED** | App resources (icons, strings) |
| `src\WeatherDesktop\Properties\Settings.Designer.cs` | **USED** | Generated settings |
| `src\WeatherDesktop\Properties\Settings.settings` | **USED** | App settings |
| `src\WeatherDesktop\Properties\Menu.Designer.cs` | **USED** | Generated menu strings |
| `src\WeatherDesktop\Properties\Menu.resx` | **USED** | Menu strings |
| `src\WeatherDesktop\Properties\Messages.Designer.cs` | **USED** | Generated message strings |
| `src\WeatherDesktop\Properties\Messages.resx` | **USED** | Message strings |
| `src\WeatherDesktop\Properties\Prompts.Designer.cs` | **USED** | Generated prompt strings |
| `src\WeatherDesktop\Properties\Prompts.resx` | **USED** | Prompt strings |
| `src\WeatherDesktop\Properties\Titles.Designer.cs` | **USED** | Generated title strings |
| `src\WeatherDesktop\Properties\Titles.resx` | **USED** | Title strings |
| `src\WeatherDesktop\Properties\Warnings.Designer.cs` | **USED** | Generated warning strings |
| `src\WeatherDesktop\Properties\Warnings.resx` | **USED** | Warning strings |

#### Resources
| File | Status | Purpose |
|------|--------|---------|
| `src\WeatherDesktop\Martz90-Hex-Weather-2.ico` | **USED** | App icon |
| `src\WeatherDesktop\Resources\*.ico` | **USED** | Weather condition icons (light + dark variants) |
| `src\WeatherDesktop\Services\resources\us-zip-code-latitude-and-longitude.csv` | **USED** | Zipcode â†’ lat/long data |
| `src\WeatherDesktop\app.config` | **USED** | Application config |
| `src\WeatherDesktop\packages.config` | **USED** | NuGet package references |
| `src\WeatherDesktop\Properties\app.manifest` | **USED** | Application manifest |

---

### 3. WEATHERDESKTOP.SHARED PROJECT FILES (USED â€” compiled into WeatherDesktop.Shared.csproj)

| File | Status | Purpose |
|------|--------|---------|
| `src\WeatherDesktop.Shared\Extentions.cs` | **USED** | Extension methods (ToBitArray, ToInt, Between, AddOrUpdate, etc.) |
| `src\WeatherDesktop.Shared\Handlers\AppSetttingsHandler.cs` | **USED** | AppSettings read/write (Weather, SunRiseSet, DeniedDays, DeniedHours, HourUpdate) |
| `src\WeatherDesktop.Shared\Handlers\EncryptedAppSettingsHandler.cs` | **USED** | Encrypted config (LatLong, zipcode) via ProtectedData |
| `src\WeatherDesktop.Shared\Handlers\InputHandler.cs` | **USED** | VB InputBox wrapper |
| `src\WeatherDesktop.Shared\Handlers\LatLongHandler.cs` | **USED** | Lat/Lng property accessor |
| `src\WeatherDesktop.Shared\Handlers\MemCacheHandler.cs` | **USED** | MemoryCache wrapper |
| `src\WeatherDesktop.Shared\Handlers\WebHandler.cs` | **USED** | HTTP client (HttpWebRequest CallSite) |
| `src\WeatherDesktop.Shared\Handlers\ZipcodeHandler.cs` | **USED** | Zipcode management (GetZip, TryGetZip, Rawzip, ZipMenuItem) |
| `src\WeatherDesktop.Shared\Interfaces\ILatLongInterface.cs` | **USED** | Latitude()/Longitude()/worked() interface |
| `src\WeatherDesktop.Shared\Interfaces\IClassName.cs` | **USED** | ClassName metadata interface for MEF |
| `src\WeatherDesktop.Shared\Interfaces\ISharedInterface.cs` | **USED** | Plugin interface (Invoke, Debug, SettingsItems, ThrownException, Load) |
| `src\WeatherDesktop.Shared\Interfaces\ISharedWeatherinterface.cs` | **USED** | Weather plugin interface |
| `src\WeatherDesktop.Shared\Interfaces\IsharedSunRiseSetInterface.cs` | **USED** | Sunrise/Sunset plugin interface |
| `src\WeatherDesktop.Shared\Interfaces\ISharedResponse.cs` | **USED** | Empty response marker interface |
| `src\WeatherDesktop.Shared\Interfaces\objects\WeatherResponse.cs` | **USED** | Weather response DTO |
| `src\WeatherDesktop.Shared\Interfaces\objects\SunRisesetResponse.cs` | **USED** | Sunrise/Sunset response DTO |
| `src\WeatherDesktop.Shared\Shared\ErrorHandler.cs` | **USED** | Windows EventLog error handler |
| `src\WeatherDesktop.Shared\Shared\SharedObjects.cs` | **USED** | WeatherTypes enum + Obsolete wrapper classes |
| `src\WeatherDesktop.Shared\Properties\AssemblyInfo.cs` | **USED** | Assembly metadata |
| `src\WeatherDesktop.Shared\Properties\Resources.Designer.cs` | **USED** | Generated resources |
| `src\WeatherDesktop.Shared\Properties\Resources.resx` | **USED** | App resources |

---

### 4. PLUGINS\INTERNAL.FLATFILE PROJECT FILES (USED â€” compiled into Internal.flatfile.csproj)

| File | Status | Purpose |
|------|--------|---------|
| `src\Internal.flatfile\LatLongFlatFileLookup.cs` | **USED** | Flat-file lat/long lookup from zipcode CSV |
| `src\Internal.flatfile\Objects\Geography.cs` | **USED** | Lat/long data object |
| `src\Internal.flatfile\Objects\ZipRowItem.cs` | **USED** | Zipcode row data object |
| `src\Internal.flatfile\Properties\AssemblyInfo.cs` | **USED** | Assembly metadata |
| `src\Internal.flatfile\Properties\Resources.Designer.cs` | **USED** | Generated resources |
| `src\Internal.flatfile\Properties\Resources.resx` | **USED** | App resources |
| `src\Internal.flatfile\Resources\ZipCodeItems.txt` | **USED** | Zipcode data file |

---

### 5. PROJECTS / FILES NOT IN Default.sln â€” DEAD CODE (CAN BE REMOVED)

#### Solution files
| File | Status | Reason |
|------|--------|--------|
| `Solutions/Default.sln` | **NOT USED** | Old solution version (VS 2017) without plugins |
| `Solutions/WeatherDesktop-all.sln` | **NOT USED** | Old solution including plugin templates |

#### Plugin Templates (entire folder)
| File | Status | Reason |
|------|--------|--------|
| `Plugin Templates/c#.sln` | **NOT USED** | Template solution file |
| `Plugin Templates/vb.sln` | **NOT USED** | Template solution file |
| `Plugin Templates/cs.ExternalService.template/cs.ExternalService.template.csproj` | **NOT USED** | C# template csproj for new external services |
| `Plugin Templates/cs.ExternalService.template/WeatherSource.cs` | **NOT USED** | Template weather source code |
| `Plugin Templates/cs.ExternalService.template/SunRiseSetClass.cs` | **NOT USED** | Template sunrise/set code |
| `Plugin Templates/cs.ExternalService.template/Properties/AssemblyInfo.cs` | **NOT USED** | Template assembly info |
| `Plugin Templates/vb.ExternalService.Template/vb.ExternalService.Template.vbproj` | **NOT USED** | VB template vbproj |
| `Plugin Templates/vb.ExternalService.Template/Weather.vb` | **NOT USED** | VB template weather code |
| `Plugin Templates/vb.ExternalService.Template/SunRiseSet.vb` | **NOT USED** | VB template sunrise/set code |
| `Plugin Templates/vb.ExternalService.Template/My Project/*` | **NOT USED** | VB template My Project files |

#### NuGet packages
| File | Status | Reason |
|------|--------|--------|
| `packages/` folder | **NOT USED** | NuGet package binaries (should be restored from NuGet, not committed) |

#### Git
| File | Status | Reason |
|------|--------|--------|
| `.gitattributes` | **NOT USED** | Git line-ending attributes (not needed) |

---

### 6. PROJECTS PREVIOUSLY DOCUMENTED AS REMOVED (still absent)

| Project | Status | Note |
|---------|--------|------|
| `WeatherDesktop.Tests` | **NOT USED** | Removed per prior request |
| `SharedLibraryTests` | **NOT USED** | Orphaned test project, never integrated |

---

### Summary

- **Used:** `Default.sln`, `WeatherDesktop/`, `WeatherDesktop.Shared/`, `Plugins/Internal.flatfile/`
- **Remove:** `Plugin Templates/` (entire folder), `Solutions/Default.sln`, `Solutions/WeatherDesktop-all.sln`, `.gitattributes`


