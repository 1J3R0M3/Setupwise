<#
.SYNOPSIS
    Renders the images of the README (docs/screenshots) and of the Store listing (docs/store-screenshots) again.

.DESCRIPTION
    Windows only. Uses the real main window with fake data (tests/Setupwise.App.UiTests/ListingImages.cs), so nothing
    on this PC is read, installed or changed. The app icons are downloaded from the vendors' sites and cached in
    artifacts/icon-cache. Look at the changed images before you commit them.

.EXAMPLE
    ./scripts/Update-Screenshots.ps1
#>
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$project = Join-Path $root 'tests/Setupwise.App.UiTests'
$logs = Join-Path $root 'artifacts/screenshot-update'
New-Item $logs -ItemType Directory -Force | Out-Null

# README and Store images come from different builds. Separate output folders, so both can run at the same time.
$env:SETUPWISE_UPDATE_SCREENSHOTS = '1'
try {
    $runs = foreach ($flavor in 'Standard', 'Store') {
        $log = Join-Path $logs "$flavor.log"
        $arguments = "run --project `"$project`" -c Release -p:SetupwiseFlavor=$flavor --artifacts-path `"$(Join-Path $logs $flavor)`""
        $process = Start-Process dotnet $arguments -NoNewWindow -PassThru -RedirectStandardOutput $log -RedirectStandardError "$log.err"
        $null = $process.Handle   # or ExitCode stays empty in Windows PowerShell
        [pscustomobject]@{ Flavor = $flavor; Process = $process; Log = $log }
    }
    foreach ($run in $runs) { $run.Process.WaitForExit() }
}
finally {
    Remove-Item Env:SETUPWISE_UPDATE_SCREENSHOTS
}

foreach ($run in $runs) {
    if ($run.Process.ExitCode -ne 0) {
        Get-Content $run.Log, "$($run.Log).err" | Write-Host
        throw "The images of the $($run.Flavor) build could not be rendered"
    }
    Get-Content $run.Log | Where-Object { $_ -match 'No icon for' } | Sort-Object -Unique | ForEach-Object { Write-Warning $_.Trim() }
}
Write-Host 'Updated docs/screenshots and docs/store-screenshots. Look at the changed images before you commit them.'
