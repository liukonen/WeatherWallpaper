param(
    [Parameter(Mandatory = $true)]
    [string]$OutputDirectory
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$sourcePath = Join-Path $PSScriptRoot '..\..\images\Icon1.ico'
if (-not (Test-Path $sourcePath)) {
    throw "MSIX logo source was not found: $sourcePath"
}

New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null
$icon = New-Object System.Drawing.Icon($sourcePath)
try {
    $source = $icon.ToBitmap()
    try {
        foreach ($size in @(44, 50, 150)) {
            $bitmap = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
            try {
                $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
                try {
                    $graphics.Clear([System.Drawing.Color]::Transparent)
                    $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
                    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
                    $graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
                    $graphics.DrawImage($source, 0, 0, $size, $size)
                }
                finally {
                    $graphics.Dispose()
                }

                $name = switch ($size) {
                    44 { 'Square44x44Logo.png' }
                    50 { 'StoreLogo.png' }
                    150 { 'Square150x150Logo.png' }
                }
                $bitmap.Save((Join-Path $OutputDirectory $name), [System.Drawing.Imaging.ImageFormat]::Png)
            }
            finally {
                $bitmap.Dispose()
            }
        }
    }
    finally {
        $source.Dispose()
    }
}
finally {
    $icon.Dispose()
}
