# Windows releases

Create a release in GitHub with a numeric version tag such as `v2.1.0`, or push a matching tag. The workflow runs the test suite, builds the MSI, calculates its SHA-256 checksum, and attaches both `WeatherWallpaper-Setup-2.1.0.msi` and `WeatherWallpaper-Setup-2.1.0.msi.sha256`. If the release already exists (for example, because you created it in the GitHub UI to create the tag), the workflow uploads/replaces those assets instead of trying to create a duplicate release. If only the tag exists, the workflow creates the release. No Partner Center or package identity variables are required.

Users can download the MSI from the repository's **Releases** page and run it. It installs per-user under `%LOCALAPPDATA%\Programs\WeatherWallpaper`, adds a Start Menu shortcut, and offers a “Start WeatherWallpaper with Windows” option that is selected by default. The app files retain their published folder layout. Uninstall it from **Settings → Apps → Installed apps**.

To verify a downloaded installer in PowerShell, run `Get-FileHash .\WeatherWallpaper-Setup-2.1.0.msi -Algorithm SHA256` and compare the `Hash` value with the first value in the downloaded `.sha256` file. This detects a damaged or incomplete download; because the checksum is published alongside the installer, it does not independently prove who published either file.

The MSI is currently unsigned. Windows may show a SmartScreen warning; signing can be added later. The MSIX files are not used by this release workflow because Store identity/signing is not configured.

## Build locally

The app targets .NET Framework 4.8. The .NET 8 SDK below is only the build tool used by the release workflow; it does not change the app's target framework. To build locally, install the .NET 8 SDK and WiX Toolset 5.0.2, then add the matching UI extension once:

```powershell
dotnet tool install --global wix --version 5.0.2
wix extension add WixToolset.UI.wixext/5.0.2
```

Build the installer from the repository root:

```powershell
.\installer\build-installer.ps1 -Version 2.1.0
```

The output is `artifacts\WeatherWallpaper-Setup.msi` by default, with the checksum at `artifacts\WeatherWallpaper-Setup.msi.sha256`. Override the MSI path with `-OutputMsi` if needed; the checksum uses that path with `.sha256` appended.
