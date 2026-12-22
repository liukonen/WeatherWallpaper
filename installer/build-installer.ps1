# build-installer.ps1
# Publishes the Release build, stages default theme images + CSV,
# generates WiX authoring (.wxs), and builds an MSI installer for Windows.
# With WiX Toolset 5, install the matching UI extension once: wix extension add WixToolset.UI.wixext/5.0.0
#
# Usage: .\installer\build-installer.ps1 [-Version 2.0.0] [-OutputMsi artifacts\WeatherWallpaper-Setup.msi]

param(
    [string]$SolutionDir = (Split-Path -Parent $PSScriptRoot),
    [string]$Version = "2.0.0",
    [string]$OutputMsi = "artifacts\WeatherWallpaper-Setup.msi"
)

$ErrorActionPreference = "Stop"

# 1. Publish Release build
Write-Host "==> Publishing Release build..." -ForegroundColor Cyan
$artifactsRoot = Join-Path $SolutionDir "artifacts"
$buildRoot = Join-Path $artifactsRoot ("msi-build-" + [Guid]::NewGuid().ToString("N"))
$publishOutput = Join-Path $buildRoot "publish"
dotnet publish (Join-Path $SolutionDir "src\WeatherWallpaper.Desktop") -c Release -o $publishOutput | Out-Null
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE." }

# 2. Stage default theme images
Write-Host "==> Staging default theme images..." -ForegroundColor Cyan
New-Item -ItemType Directory -Force -Path (Join-Path $publishOutput "DefaultTheme") | Out-Null
Copy-Item (Join-Path $SolutionDir "images\default-theme\day.png") (Join-Path $publishOutput "DefaultTheme\day.png") -Force
Copy-Item (Join-Path $SolutionDir "images\default-theme\night.png") (Join-Path $publishOutput "DefaultTheme\night.png") -Force

# Ensure supporting CSV is shipped
if (-not (Test-Path (Join-Path $publishOutput "Resources\us-zip-code-latitude-and-longitude.csv"))) {
    New-Item -ItemType Directory -Force -Path (Join-Path $publishOutput "Resources") | Out-Null
    Copy-Item (Join-Path $SolutionDir "src\WeatherWallpaper.Infrastructure\Resources\us-zip-code-latitude-and-longitude.csv") (Join-Path $publishOutput "Resources") -Force
}

# 3. Generate WiX authoring (.wxs) - components for every file in the publish output
Write-Host "==> Generating WiX authoring..." -ForegroundColor Cyan
$publishDir = Resolve-Path $publishOutput
$files = Get-ChildItem $publishDir -Recurse -File | Where-Object { $_.Extension -ne '.pdb' } | Sort-Object FullName
$fileBlocks = New-Object System.Collections.Generic.List[string]
foreach ($file in $files) {
    $rel = $file.FullName.Substring($publishDir.Path.Length).TrimStart('\')
    $id = ($rel -replace '[^a-zA-Z0-9_]', '_')
    $source = [System.Security.SecurityElement]::Escape($file.FullName)
    $fileBlocks.Add("      <Component Id=`"$id`" Guid=`"*`">`n        <File Id=`"$id`" Source=`"$source`" KeyPath=`"yes`" />`n      </Component>")
}

$componentXml = ($fileBlocks -join "`n")

$generatedWxsDirectory = Join-Path $buildRoot "installer"
New-Item -ItemType Directory -Force -Path $generatedWxsDirectory | Out-Null
$wxsPath = Join-Path $generatedWxsDirectory "Product.generated.wxs"
$licenseRtfPath = Join-Path $generatedWxsDirectory "License.rtf"
$licenseText = Get-Content (Join-Path $SolutionDir "LICENSE") -Raw
$licenseRtfText = $licenseText.Replace('\\', '\\\\').Replace('{', '\{').Replace('}', '\}')
$licenseRtfText = $licenseRtfText -replace '\r?\n', '\par '
Set-Content -Path $licenseRtfPath -Value ("{\rtf1\ansi\deff0{\fonttbl{\f0 Arial;}}\f0\fs18 " + $licenseRtfText + "}") -Encoding Ascii
$wxs = @"
<?xml version="1.0" encoding="UTF-8"?>
  <Wix xmlns="http://wixtoolset.org/schemas/v4/wxs" xmlns:ui="http://wixtoolset.org/schemas/v4/wxs/ui">
  <Package Name="WeatherWallpaper" Version="$Version" Manufacturer="liuko"
    UpgradeCode="{2d1b4a9a-8c34-4c9d-9f07-1e4d5e7f9a23}" InstallerVersion="500" Compressed="yes" Scope="perMachine">
    <StandardDirectory Id="StartupFolder">
      <Component Id="StartupShortcutComponent" Guid="*">
      <RegistryValue Root="HKCU" Key="Software\WeatherWallpaper" Name="StartupShortcut"
        Type="integer" Value="1" KeyPath="yes" />
      <Shortcut Id="WeatherWallpaperStartupShortcut" Name="WeatherWallpaper"
        Target="[INSTALLFOLDER]WeatherWallpaper.Desktop.exe" WorkingDirectory="INSTALLFOLDER" />
      </Component>
    </StandardDirectory>
    <Feature Id="Complete" Title="WeatherWallpaper" Level="1">
{{components}}
      <Feature Id="StartupShortcut" Title="Start WeatherWallpaper with Windows"
        Description="Start WeatherWallpaper automatically when you sign in." Level="2">
        <ComponentRef Id="StartupShortcutComponent" />
      </Feature>
    </Feature>
    <ui:WixUI Id="WixUI_FeatureTree" />
    <WixVariable Id="WixUILicenseRtf" Value="`$(var.LicenseRtf)" />
  </Package>
</Wix>
"@

$content = $wxs -replace '\{\{components\}\}', $componentXml
Set-Content -Path $wxsPath -Value $content

# 4. Build MSI
# Generate the build-only authoring under artifacts so this script never rewrites tracked source.
Write-Host "==> Building MSI..." -ForegroundColor Cyan
$outputPath = if ([System.IO.Path]::IsPathRooted($OutputMsi)) { $OutputMsi } else { Join-Path $SolutionDir $OutputMsi }
$outputDirectory = Split-Path -Parent $outputPath
if (-not [string]::IsNullOrWhiteSpace($outputDirectory)) {
    New-Item -ItemType Directory -Force -Path $outputDirectory | Out-Null
}
Push-Location $SolutionDir
try {
    wix build -arch x86 -out $outputPath $wxsPath -b $publishOutput -ext WixToolset.UI.wixext -d "LicenseRtf=$licenseRtfPath"
    if ($LASTEXITCODE -ne 0) { throw "WiX build failed with exit code $LASTEXITCODE." }
}
finally {
    Pop-Location
    if (Test-Path $buildRoot) { Remove-Item $buildRoot -Recurse -Force }
}

Write-Host "==> Done:" -ForegroundColor Green
Write-Host "    $outputPath"
