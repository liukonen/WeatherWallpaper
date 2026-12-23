param(
    [Parameter(Mandatory = $true)][string]$SourceDirectory,
    [Parameter(Mandatory = $true)][string]$OutputPath,
    [Parameter(Mandatory = $true)][string]$Version,
    [Parameter(Mandatory = $true)][string]$IdentityName,
    [Parameter(Mandatory = $true)][string]$Publisher,
    [Parameter(Mandatory = $true)][string]$PublisherDisplayName
)

$ErrorActionPreference = 'Stop'
if ($Version -notmatch '^v?(\d+)\.(\d+)\.(\d+)(?:\.(\d+))?$') {
    throw "Version '$Version' must be numeric, e.g. v1.2.3 or 1.2.3.4."
}
$revision = if ($Matches[4]) { $Matches[4] } else { '0' }
$version = '{0}.{1}.{2}.{3}' -f $Matches[1], $Matches[2], $Matches[3], $revision
$source = (Resolve-Path $SourceDirectory).Path
$output = [IO.Path]::GetFullPath($OutputPath)
New-Item -ItemType Directory -Force -Path (Split-Path -Parent $output) | Out-Null
$stage = Join-Path (Split-Path -Parent $output) ('.WeatherWallpaper-Msix-' + [guid]::NewGuid().ToString('N'))

try {
    New-Item -ItemType Directory -Path $stage | Out-Null
    Copy-Item (Join-Path $source '*') $stage -Recurse -Force
    New-Item -ItemType Directory -Force -Path (Join-Path $stage 'Assets') | Out-Null
    Copy-Item (Join-Path $PSScriptRoot 'Assets\*') (Join-Path $stage 'Assets') -Force
    Get-ChildItem $stage -Filter *.pdb -Recurse -File | Remove-Item -Force

    [xml]$manifest = Get-Content (Join-Path $PSScriptRoot 'AppxManifest.xml') -Raw
    $ns = New-Object System.Xml.XmlNamespaceManager($manifest.NameTable)
    $ns.AddNamespace('appx', 'http://schemas.microsoft.com/appx/manifest/foundation/windows10')
    $identity = $manifest.SelectSingleNode('/appx:Package/appx:Identity', $ns)
    $displayName = $manifest.SelectSingleNode('/appx:Package/appx:Properties/appx:PublisherDisplayName', $ns)
    if ($null -eq $identity -or $null -eq $displayName) { throw 'The package manifest is missing identity metadata.' }
    $identity.SetAttribute('Version', $version)
    $identity.SetAttribute('Name', $IdentityName.Trim())
    $identity.SetAttribute('Publisher', $Publisher.Trim())
    $displayName.InnerText = $PublisherDisplayName.Trim()
    $manifest.Save((Join-Path $stage 'AppxManifest.xml'))

    $kitRoot = Join-Path ${env:ProgramFiles(x86)} 'Windows Kits\10\bin'
    $makeAppx = Get-ChildItem $kitRoot -Filter makeappx.exe -Recurse -File |
        Where-Object { $_.FullName -match '\\x64\\makeappx\.exe$' } |
        Sort-Object { [version]($_.Directory.Parent.Name) } -Descending |
        Select-Object -First 1
    if ($null -eq $makeAppx) { throw "makeappx.exe was not found under '$kitRoot'." }
    & $makeAppx.FullName pack /d $stage /p $output
    if ($LASTEXITCODE -ne 0) { throw "MakeAppx failed with exit code $LASTEXITCODE." }
}
finally {
    if (Test-Path $stage) { Remove-Item $stage -Recurse -Force -ErrorAction SilentlyContinue }
}
