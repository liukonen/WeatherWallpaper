# Potential Bugs in WeatherWallpaper

## 1. MSWeather API Dependency
Location: src/WeatherWallpaper.Infrastructure/Providers/MSWeatherProvider.cs
Issue: Uses weather.service.msn.com which is retired by Microsoft
Impact: Current weather data may fail to load even with a valid ZIP code
Mitigation: Provider returns a clear error message with instructions to set MSWeather.ZipCode

## 2. Icon Loading Fallback
Location: src/WeatherWallpaper.Desktop/Presentation/Views/ForecastPopup.cs and MainApp.cs
Issue: When icon files are missing or corrupted, previously no fallback icon was shown
Impact: Tray/popup UI could appear broken or blank, blocking access to settings
Mitigation: Added fallback to Dark-Frigid.ico in ForecastPopup and Clear_day.ico in MainApp

## 3. Forecast Day Limit
Location: src/WeatherWallpaper.Desktop/Presentation/Views/ForecastPopup.cs
Issue: Was limited to 3 days with forecasts.Take(3)
Impact: User requested expanded support for more forecast days
Mitigation: Expanded to show all forecast days, with height cap and AutoScroll

## 4. Dark Icon Availability
Location: src/WeatherWallpaper.Desktop/WeatherWallpaper.Desktop.csproj
Issue: Dark icon variants (Dark-*.ico) were not included in the project output
Impact: Popup could not show dark icons even though they exist in the images folder
Mitigation: Added dark icon content entries to csproj with CopyToOutputDirectory

## 5. Weather Provider Contract Consistency
Location: src/WeatherWallpaper.Contracts/Abstractions/IWeatherProvider.cs
Issue: All providers must implement GetForecast, but MSWeather throws NotSupportedException
Impact: Inconsistent API behavior across providers; popup shows no forecast for MSWeather
Mitigation: MSWeather implements the interface with a clear error message returning empty forecast

## 6. OpenWeather Forecast Granularity
Location: src/WeatherWallpaper.Infrastructure/Providers/OpenWeatherMapper.cs
Issue: /data/2.5/forecast returns 3-hourly intervals; mapper takes the first 3 entries
Impact: Forecast rows show 9 hours of data instead of 3 full days
Mitigation: Group entries by calendar day and compute daily high/low

## 7. Time Zone Handling
Location: Various places in the codebase
Issue: Weather data may be in UTC but expected to be local time
Impact: Potential mismatch between displayed time and actual weather conditions
Mitigation: Providers should convert timestamps with TimeZoneInfo (added ToLocalTime() conversion in OpenWeatherMapper and OpenMeteoMapper)

## 8. Memory Leak Potential
Location: src/WeatherWallpaper.Desktop/Presentation/Views/ForecastPopup.cs
Issue: Icon.ToBitmap() bitmaps are assigned to PictureBox but never disposed on close
Impact: Minor accumulated memory/GDI handle usage each time the popup opens
Mitigation: Added _loadedBitmaps tracking list and Dispose(bool) override to dispose bitmaps; MainApp.Dispose() now disposes cached icons

## 9. Icon Cache Growth
Location: src/WeatherWallpaper.Desktop/MainApp.cs (_iconCache)
Issue: Icon cache never evicts entries; each new condition/period path adds an Icon
Impact: Small but unbounded native handle usage over a long session
Mitigation: Added cache eviction with maximum of 32 entries; oldest entries removed when exceeded

## 10. MSWeather Sky Code Gaps
Location: src/WeatherWallpaper.Infrastructure/Providers/MSWeatherProvider.cs
Issue: SkyCodeMap does not cover codes 15, 18, 19, 34, 37, 38, 40, 41, 44, 45, 46, 47
Impact: Unmapped codes fall back to WeatherCondition.Unknown and the default icon
Mitigation: Extended the dictionary with the remaining MSN sky codes

## 11. Nullable Warnings in MSWeatherProvider
Location: src/WeatherWallpaper.Infrastructure/Providers/MSWeatherProvider.cs
Issue: CS8600/CS8602/CS8603 nullable warnings for possible null value conversions
Impact: Compiler warnings about potential null reference issues
Mitigation: Added null checks and proper nullable handling throughout the provider

## 12. ForecastPopup Bitmap Disposal
Location: src/WeatherWallpaper.Desktop/Presentation/Views/ForecastPopup.cs
Issue: Loaded bitmaps from Icon.ToBitmap() not tracked for disposal
Impact: Potential GDI resource leak over many popup sessions
Mitigation: Added _loadedBitmaps List<Bitmap> field and protected override Dispose(bool) to dispose all tracked bitmaps

## 13. MainApp Icon Cache Disposal
Location: src/WeatherWallpaper.Desktop/MainApp.cs
Issue: Cached Icon objects not disposed when MainApp is disposed
Impact: Native GDI handles leaked over application lifetime
Mitigation: Added icon disposal loop in Dispose() method that iterates _iconCache.Values and calls Dispose() on each

## 14. OpenWeather Forecast Date Grouping
Location: src/WeatherWallpaper.Infrastructure/Providers/OpenWeatherMapper.cs
Issue: Original MapForecast took first 3 items from 3-hourly list without grouping by day
Impact: Only 9 hours of forecast data shown instead of 3 full days with high/low temperatures
Mitigation: Complete rewrite to group items by calendar day (using ToLocalTime()) and compute daily max/min

## 15. Open-Meteo Forecast Date Handling
Location: src/WeatherWallpaper.Infrastructure/Providers/OpenMeteoMapper.cs
Issue: Forecast dates assumed UTC without converting to local time
Impact: Forecast days could be displayed in wrong timezone
Mitigation: Added ToLocalTime() conversion for both current weather and forecast dates

## 16. Sky Code Mapping Completeness
Location: src/WeatherWallpaper.Infrastructure/Providers/MSWeatherProvider.cs
Issue: Original SkyCodeMap was missing 12 sky codes (15, 18, 19, 34, 37, 38, 40, 41, 44, 45, 46, 47)
Impact: Those codes mapped to WeatherCondition.Unknown instead of appropriate condition
Mitigation: Added all missing codes with proper mappings: Snow (15, 41, 46), Rain (18, 40, 45), Thunderstorm (37, 38, 47), PartlyCloudy (34), Unknown (19, 44)