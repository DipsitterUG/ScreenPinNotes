# Update check: install the PREVIOUS release, let it update itself to the latest one
# through the real GitHub feed (--selftest-update), confirm the version and start the result.
param(
    [Parameter(Mandatory)][string]$PreviousSetupPath,
    [Parameter(Mandatory)][string]$PreviousVersion,
    [Parameter(Mandatory)][string]$LatestVersion,
    [Parameter(Mandatory)][string]$OutDir,
    [int]$AliveSeconds = 20,
    [int]$ApplyWaitSeconds = 120
)
. (Join-Path $PSScriptRoot 'Common.ps1')
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$resultFile = Join-Path $OutDir 'selftest-update.json'
try {
    Clear-Install
    Install-Setup $PreviousSetupPath
    Assert-Version (Get-InstalledVersion 'previous release') $PreviousVersion 'previous release'

    Write-Step 'Running --selftest-update against the live feed'
    # The token only lifts the anonymous API limit of shared runner IPs; it is read from the
    # environment (SCREENPINNOTES_GITHUB_TOKEN) by the app in this headless mode only.
    $p = Start-Process -FilePath $script:ExePath -ArgumentList '--selftest-update', "`"$resultFile`"" -PassThru
    if (-not $p.WaitForExit(300000)) { $p | Stop-Process -Force; throw '--selftest-update hung (300 s).' }
    if (-not (Test-Path $resultFile)) { throw "--selftest-update wrote no result file (exit code $($p.ExitCode))" }
    $result = Get-Content $resultFile -Raw | ConvertFrom-Json
    Write-Host ($result | ConvertTo-Json)
    if ($p.ExitCode -ne 0) { throw "--selftest-update exit code $($p.ExitCode): $($result.error)" }
    if ($result.error) { throw "--selftest-update reported an error: $($result.error)" }
    if ($result.foundVersion -ne $LatestVersion) { throw "Feed offered '$($result.foundVersion)', expected '$LatestVersion'" }
    if (-not $result.downloaded) { throw 'Update was not downloaded.' }
    if (-not $result.applied) { throw 'Update was not scheduled for apply.' }

    Write-Step "Waiting up to $ApplyWaitSeconds s for the update to be applied"
    $deadline = (Get-Date).AddSeconds($ApplyWaitSeconds)
    $now = $null
    do {
        Start-Sleep -Seconds 5
        try { $now = Get-InstalledVersion 'after update' } catch { Write-Host "(not readable yet: $($_.Exception.Message))" }
    } while ($now -ne $LatestVersion -and (Get-Date) -lt $deadline)
    Assert-Version $now $LatestVersion 'after update'
    Assert-AppStaysAlive $AliveSeconds 'updated app'
    @{ check = 'update'; ok = $true; from = $PreviousVersion; to = $LatestVersion } | ConvertTo-Json |
        Set-Content (Join-Path $OutDir 'update.json')
}
catch {
    @{ check = 'update'; ok = $false; error = $_.Exception.Message } | ConvertTo-Json |
        Set-Content (Join-Path $OutDir 'update.json')
    throw
}
finally {
    Stop-App
    Save-Logs $OutDir 'update'
}
