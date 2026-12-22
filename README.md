# WeatherWallpaper

Tags: `C#` `.NET Framework 4.8` `WinForms` `Built-in Provider Registry` `REST APIs`

## Dynamic Wallpaper Daemon with Weather Awareness

### Context/Story

WeatherWallpaper is a .NET Framework 4.8 tray application with separated contracts, core orchestration, infrastructure, and WinForms composition. Built-in providers are wired explicitly in the Desktop composition root; runtime plugin discovery is not enabled.

### Architecture & Decisions

- **Compile-time composition:** Open-Meteo is the default global provider, with NOAA/Weather.gov for U.S. locations and optional OpenWeather support. No runtime assembly discovery or plugin loading is used.
- **Day/Night-only mode:** Uses the local solar calculator and theme day/night slots without calling a weather provider.
- **Time-based scheduling:** Uses a timer and configurable update exclusions. Day/Night-only mode never invokes weather APIs.
- **System tray integration:** Runs as a quiet notification icon, with zero visual footprint until user interaction.
- **Windows Registry + P/Invoke:** Utilizes direct registry writes and low-level DLL calls (SystemParametersInfo) for atomic wallpaper changes, avoiding the need for external tools.
- **Safe theme archives:** New themes use `config.yml`; imports enforce path, file type, entry-count, and expanded-size limits and never load code from archives.

### Key Features

- **Day/Night Wallpaper Switching:** Separate imagery for daylight and night hours based on computed sunrise/sunset times.
- **Day/Night Only:** Weather-independent mode for solar wallpaper schedules.
- **Weather-Aware Imagery:** Maps current weather conditions (clear, cloudy, rain, snow, etc.) to corresponding wallpaper sets.
- **Built-in provider extensibility:** Developers can implement a provider contract and wire it in `src/WeatherWallpaper.Desktop/CompositionRoot.cs`.
- **Granular Scheduling Control:** Users can exclude specific hours or weekdays from wallpaper updates via BitArray masks.
- **Configurable Providers:** Users select active weather sources, and the fallback chain executes on failure.
- **Custom Theme Support:** Load wallpaper themes from compressed archives; zip-based distribution allows easy theme sharing and installation.

### Quick Start

1. **Build:** Run `dotnet build Default.sln` (requires .NET Framework 4.8 reference assemblies).
2. **Run:** Execute `WeatherWallpaper.Desktop.exe`, which launches as a system tray application.
3. **Configure:** Right-click the tray icon → Settings. Select the active weather provider and configure exclusion hours.
4. **Verify:** Observe wallpaper changes on the hour (or as configured in the settings).

### 🚀 Features Overview

WeatherWallpaper is a dynamic wallpaper daemon that transforms your desktop into a live reflection of the weather and time of day. It offers a wide range of features that make it an ideal choice for developers and users who want a personalized and responsive desktop experience. Whether you're a developer looking to contribute new weather sources or a user seeking a visually engaging wallpaper experience, this project provides a seamless and efficient solution.

### 🧱 Technology Stack

WeatherWallpaper is built using the following technologies:

- **Frontend:** C#, WinForms
- **Provider Architecture:** Explicit built-in registry
- **Data Integration:** REST APIs (Open-Meteo, Weather.gov, OpenWeather, sunrise/sunset)
- **System Integration:** Windows Registry, P/Invoke for low-level system calls
- **File Management:** ZipArchiveEntry for custom theme compression and distribution

### 🤝 Contributing Guidelines

We welcome contributions from the community! To get started, follow these steps:

1. **Fork** the repository on GitHub.
2. **Create a new branch** for your changes:
   ```bash
   git checkout -b feature/your-feature-name
   ```
3. **Make your changes and commit them**:
   ```bash
   git commit -m "Your commit message"
   ```
4. **Push your changes to your fork**:
   ```bash
   git push origin feature/your-feature-name
   ```
5. **Create a pull request** on GitHub.

### 📄 License

WeatherWallpaper is licensed under the Microsoft Public License (Ms-PL) license. See the [LICENSE] file for more information.

## Additional Credit

- Weather icons provided by [weather-iconic](https://github.com/jackd248/weather-iconic/)
- Main icon provided by Martz90, [IconArchive](http://www.iconarchive.com/artist/martz90.html)
- Stock sunrise/set service is from [sunrise-sunset.org](https://sunrise-sunset.org)
- Stock weather data is from [weather.gov](https://www.weather.gov/)

## Windows releases

Windows tags are built into unsigned MSIX Store-submission packages. Download the `WeatherWallpaper-StoreSubmission` Actions artifact and submit it through Partner Center; Microsoft signs Store packages after certification. Direct-download SignPath signing is disabled for now.

## Code signing policy

For Microsoft Store-only distribution, Microsoft signs the Store package after certification. If direct downloads are enabled, free code signing provided by SignPath.io, certificate by SignPath Foundation. See the [Code signing policy](docs/CODE_SIGNING_POLICY.md); complete maintainer, reviewer, and approver assignments before applying.
