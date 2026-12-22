# build-installer.ps1
# Publishes the Release build, stages default theme images + CSV,
# generates WiX authoring (.wxs), and builds an MSI installer for Windows.
#
# Usage: .\installer\build-installer.ps1 [-Version 1.0.0] [-OutputMsi artifacts\WeatherWallpaper-Setup.msi]

param(
    [string]$SolutionDir = (Split-Path -Parent $PSScriptRoot),
    [string]$Version = "1.0.0",
    [string]$OutputMsi = "artifacts\WeatherWallpaper-Setup.msi"
)

$ErrorActionPreference = "Stop"

# 1. Publish Release build
Write-Host "==> Publishing Release build..." -ForegroundColor Cyan
$publishOutput = Join-Path $SolutionDir "artifacts\publish"
dotnet publish (Join-Path $SolutionDir "src\WeatherWallpaper.Desktop") -c Release -o $publishOutput | Out-Null

# 2. Stage default theme images
Write-Host "==> Staging default theme images..." -ForegroundColor Cyan
New-Item -ItemType Directory -Force -Path (Join-Path $publishOutput "DefaultTheme") | Out-Null
Copy-Item (Join-Path $SolutionDir "images\default-theme\day.png") (Join-Path $publishOutput "DefaultTheme\day.png") -Force
Copy-Item (Join-Path $SolutionDir "images\default-theme\night.png") (Join-Path $publishOutput "DefaultTheme\night.png") -Force

# Ensure supporting CSV is shipped
if (-not (Test-Path (Join-Path $publishOutput "Resources\us-zip-code-latitude-and-longitude.csv"))) {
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
    $source = $file.FullName
    $fileBlocks.Add("      <Component Id=`"$id`" Guid=`"*`">`n        <File Id=`"$id`" Source=`"$source`" KeyPath=`"yes`" />`n      </Component>")
}

$componentXml = ($fileBlocks -join "`n")

$wxsPath = Join-Path $SolutionDir "installer\Product.wxs"
$wxs = @"
<?xml version="1.0" encoding="UTF-8"?>
<Wix xmlns="http://wixtoolset.org/schemas/v4/wxs">
  <Package Name="WeatherWallpaper" Version="1.0.0" Manufacturer="liuko"
    UpgradeCode="{2d1b4a9a-8c34-4c9d-9f07-1e4d5e7f9a23}" InstallerVersion="500" Compressed="yes" Scope="perMachine">
    <Feature Id="Complete" Title="WeatherWallpaper" Level="1">
{{components}}
    </Feature>
  </Package>
</Wix>
"@

$content = $wxs -replace '\{\{components\}\}', $componentXml
Set-Content -Path $wxsPath -Value $content

# 4. Build MSI
# Build using wix.exe with binder path pointing to the publish output folder.
Write-Host "==> Building MSI..." -ForegroundColor Cyan
wix build -arch x86 -out $OutputMsi $wxsPath -b $publishOutput -d Version=$Version

Write-Host "==> Done:" -ForegroundColor Green
Write-Host "    $OutputMsi"