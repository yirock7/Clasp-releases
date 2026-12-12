# Opt-in Windows regression check for the 0.9.0 crash. This launches the installed app
# with its normal Bluetooth, playback and saved settings, and leaves it running.
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [version]$ExpectedVersion,
    [ValidateRange(5, 60)]
    [int]$StableSeconds = 10
)

$ErrorActionPreference = 'Stop'
$local = [Environment]::GetFolderPath([Environment+SpecialFolder]::LocalApplicationData)
$exe = Join-Path $local 'Programs\Clasp\Clasp.exe'
$log = Join-Path $local 'Clasp\hub.log'
$version = [version](Get-Item -LiteralPath $exe).VersionInfo.FileVersion
if ($version.ToString(3) -ne $ExpectedVersion.ToString(3)) { throw "Unexpected installed Clasp version $version." }
if (Get-Process -Name Clasp -ErrorAction SilentlyContinue) { throw 'Exit Clasp before testing cold startup.' }

$started = Get-Date
$app = Start-Process -FilePath $exe -ArgumentList '--transport=ble', '--show=flyout' -WorkingDirectory (Split-Path -Parent $exe) -PassThru
$deadline = $started.AddSeconds(30)
$opened = $null
do {
    if ($app.WaitForExit(250)) { throw "Clasp exited during tray startup (code $($app.ExitCode))." }
    if (Test-Path -LiteralPath $log -PathType Leaf) {
        # Only inspect this launch. The log can roll over during discovery.
        $lines = @(Get-Content -LiteralPath $log -Tail 120 | Where-Object {
            $_.Length -ge 23 -and $_.Substring(0, 23) -ge $started.ToString('yyyy-MM-dd HH:mm:ss.fff')
        })
        if ($lines -match 'Fatal \(|Unhandled:|Flyout (open|refit|prewarm) failed') {
            throw 'Clasp logged a startup or tray layout failure.'
        }
        if (-not $opened -and $lines -match 'Flyout open: anchor=') { $opened = Get-Date }
    }
    if (-not $opened -and (Get-Date) -gt $deadline) { throw 'No tray opening recorded. Check that the welcome guide is complete.' }
} until ($opened -and ((Get-Date) - $opened).TotalSeconds -ge $StableSeconds)

$app.Refresh()
if ($app.HasExited -or -not $app.Responding) { throw 'Clasp stopped responding after opening the tray panel.' }
Write-Host "Clasp $version opened the tray panel and stayed running for $StableSeconds seconds (PID $($app.Id))."
