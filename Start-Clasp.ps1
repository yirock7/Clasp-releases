<#
.SYNOPSIS
Starts the Release build of Clasp that you built from this checkout.

.DESCRIPTION
Build first (see docs/BUILDING.md). If Clasp is already running, this script leaves it alone.
The tray panel opens on start. Add -Settings to open Settings instead.

.EXAMPLE
.\Start-Clasp.ps1 -Settings
#>
param(
    [switch]$Settings
)

$exePath = Join-Path $PSScriptRoot 'windows\hub\src\AppleDeviceHub.App\bin\x64\Release\net10.0-windows10.0.19041.0\win-x64\Clasp.exe'

if (-not (Test-Path -LiteralPath $exePath -PathType Leaf)) {
    Write-Error @"
Clasp's Release build was not found at:
  $exePath

Build it first with:
  dotnet build `"$PSScriptRoot\windows\hub\src\AppleDeviceHub.App\AppleDeviceHub.App.csproj`" --configuration Release -p:Platform=x64
"@
    exit 1
}

$existing = Get-Process -Name 'Clasp' -ErrorAction SilentlyContinue
if ($existing) {
    Write-Host 'Clasp is already running. The existing process was left untouched.'
    exit 0
}

$show = if ($Settings) { '--show=settings' } else { '--show=flyout' }
Start-Process -FilePath $exePath `
    -ArgumentList @('--transport=ble', $show) `
    -WorkingDirectory (Split-Path -Parent $exePath)
