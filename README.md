# WeatherWallpaper

**A lightweight Windows tray application that changes your desktop wallpaper to match the current weather or day/night cycle.**

---

## What it does

- **Automatic wallpaper changes** – Every few minutes the app fetches the current weather (or just the time of day) and sets a static wallpaper that reflects the condition.
- **Two modes** –  
  * **Day/Night only** – No weather data needed; the wallpaper switches between day and night based on your location’s sunrise/sunset.  
  * **Weather + Day/Night** – Uses a weather provider to pick a wallpaper for conditions such as clear, rain, snow, or thunderstorm, each with a day and night variant.
- **Weather providers** – By default it uses **Open‑Meteo** (global coverage). If you’re in the U.S., it can also use the **NOAA/Weather.gov** service. You can optionally add an **OpenWeather** API key for worldwide coverage.
- **Location sources** – The app can determine your location automatically via Windows geolocation, your IP address, or you can manually enter coordinates or a U.S. ZIP code.
- **Temperature unit** – Toggle between °F and °C from the tray menu.
- **Custom themes** – The default theme includes images for several weather conditions, but you can import or export themes as ZIP files. Each theme defines which image to show for each condition and for day/night.
- **Tray integration** – Runs quietly in the system notification area. Right‑click the icon to refresh, open settings, change the provider, switch modes, edit location, or view the about box.
- **Static wallpapers only** – The app never animates video loops; it simply sets a still image as your Windows desktop background.

---

## Quick start

1. **Build** – Run `dotnet build Default.sln` (requires .NET Framework 4.8 reference assemblies).  
2. **Run** – Execute `WeatherWallpaper.Desktop.exe`. The app appears as a tray icon.  
3. **Configure** – Right‑click the tray icon → **Settings**.  
   - Choose a weather provider.  
   - Set or edit your location.  
   - Toggle Fahrenheit/Celsius.  
   - Switch between Day/Night only and Weather + Day/Night modes.  
   - Import or export custom themes (ZIP format).  
4. **Watch** – The wallpaper will update automatically to match the current weather or day/night cycle.

---

## Features at a glance

- ✅ Automatic wallpaper updates every ~5 minutes  
- ✅ Day/Night only mode (no weather data required)  
- ✅ Weather‑aware wallpapers for clear, rain, snow, thunderstorm (day & night)  
- ✅ Multiple weather providers (Open‑Meteo, NOAA/Weather.gov for U.S., optional OpenWeather)  
- ✅ Location via GPS, IP, or manual coordinates/ZIP  
- ✅ Temperature unit (°F / °C) toggle  
- ✅ Import/export custom themes as ZIPs  
- ✅ System‑tray resident, zero visual footprint until you interact  
- ✅ Static wallpapers only – no animated video loops  

---

## Building & running

```powershell
dotnet build Default.sln   # .NET Framework 4.8
.\WeatherWallpaper.Desktop.exe
```

---

## License

WeatherWallpaper is licensed under the Microsoft Public License (Ms‑PL). See the `LICENSE` file for details.

---

## Credits

- Weather icons from [weather-iconic](https://github.com/jackd248/weather-iconic/).
- Main icon by Martz90 (IconArchive).
- Sunrise/sunset data from [sunrise‑sunset.org](https://sunrise-sunset.org).
- Weather data from [weather.gov](https://www.weather.gov/).