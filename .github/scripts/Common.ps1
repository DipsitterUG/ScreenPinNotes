# Shared helpers for the install and update checks. Dot-source this file.
# Every check throws on failure so the workflow step (and therefore the workflow) fails.

$ErrorActionPreference = 'Stop'

$script:InstallDir = Join-Path $env:LOCALAPPDATA 'ScreenPinNotes'
$script:ExePath    = Join-Path $script:InstallDir 'current\ScreenPinNotes.exe'
$script:DataDir    = Join-Path $env:APPDATA 'ScreenPinNotes'

function Write-Step([string]$Message) { Write-Host "=== $Message" -ForegroundColor Cyan }

function Stop-App {
    Get-Process -Name 'ScreenPinNotes' -ErrorAction SilentlyContinue | Stop-Process -Force
    Start-Sleep -Seconds 2
}

# Copies the app logs and the Velopack logs into $OutDir\<Label>\ so they can be uploaded.
function Save-Logs([string]$OutDir, [string]$Label) {
    $target = Join-Path $OutDir $Label
    New-Item -ItemType Directory -Force -Path $target | Out-Null
    $appLogs = Join-Path $script:DataDir 'logs'
    if (Test-Path $appLogs) { Copy-Item $appLogs (Join-Path $target 'app-logs') -Recurse -Force }
    if (Test-Path $script:InstallDir) {
        Get-ChildItem $script:InstallDir -Recurse -Include '*.log', '*.txt' -File -ErrorAction SilentlyContinue |
            Where-Object { $_.FullName -notlike '*\current\*' -and $_.FullName -notlike '*\packages\*' } |
            ForEach-Object { Copy-Item $_.FullName (Join-Path $target ('velopack-' + $_.Name)) -Force }
    }
}

# Removes the installation (but not the notes in %AppData%).
function Clear-Install {
    Stop-App
    if (Test-Path $script:InstallDir) {
        for ($i = 0; $i -lt 5; $i++) {
            try { Remove-Item $script:InstallDir -Recurse -Force -ErrorAction Stop; break }
            catch { Start-Sleep -Seconds 3; if ($i -eq 4) { throw } }
        }
    }
    if (Test-Path $script:InstallDir) { throw "Could not remove $script:InstallDir" }
}

# Runs the Setup.exe silently and waits until the installed exe exists.
function Install-Setup([string]$SetupPath) {
    if (-not (Test-Path $SetupPath)) { throw "Setup file not found: $SetupPath" }
    Write-Step "Silent install of $SetupPath ($([math]::Round((Get-Item $SetupPath).Length / 1MB, 1)) MB)"
    $p = Start-Process -FilePath $SetupPath -ArgumentList '--silent' -PassThru
    if (-not $p.WaitForExit(180000)) { $p | Stop-Process -Force; throw 'Setup.exe did not finish within 180 s.' }
    Write-Host "Setup exit code: $($p.ExitCode)"
    $deadline = (Get-Date).AddSeconds(60)
    while (-not (Test-Path $script:ExePath) -and (Get-Date) -lt $deadline) { Start-Sleep -Seconds 2 }
    if (-not (Test-Path $script:ExePath)) { throw "Installed exe missing after setup: $script:ExePath" }
    # The installer may start the app itself; the checks control when it runs.
    Start-Sleep -Seconds 3
    Stop-App
}

# Reads the version of the installed app through --version-file.
function Get-InstalledVersion([string]$Where) {
    $file = Join-Path ([IO.Path]::GetTempPath()) ("spn-version-" + [guid]::NewGuid().ToString('N') + '.txt')
    $p = Start-Process -FilePath $script:ExePath -ArgumentList '--version-file', "`"$file`"" -PassThru
    if (-not $p.WaitForExit(60000)) { $p | Stop-Process -Force; throw "--version-file hung ($Where)" }
    if ($p.ExitCode -ne 0) { throw "--version-file exit code $($p.ExitCode) ($Where)" }
    if (-not (Test-Path $file)) { throw "--version-file wrote nothing ($Where)" }
    return (Get-Content $file -Raw).Trim()
}

function Assert-Version([string]$Actual, [string]$Expected, [string]$Where) {
    if ($Actual -ne $Expected) { throw "Version mismatch ($Where): installed '$Actual', expected '$Expected'" }
    Write-Host "OK version $Actual ($Where)"
}

# Starts the app normally, checks it is still alive after $Seconds, then stops it.
function Assert-AppStaysAlive([int]$Seconds, [string]$Where) {
    Write-Step "Starting the app ($Where), checking after $Seconds s"
    $p = Start-Process -FilePath $script:ExePath -PassThru
    Start-Sleep -Seconds $Seconds
    $alive = -not $p.HasExited
    $exit = if ($p.HasExited) { $p.ExitCode } else { $null }
    Stop-App
    if (-not $alive) { throw "App exited within $Seconds s (exit code $exit) ($Where)" }
    Write-Host "OK app alive after $Seconds s ($Where)"
}
