# Fresh-install check: silent install of a Setup.exe, version check, normal start.
# -SetupPath may be a local file or an https URL (the stable "latest" link).
param(
    [Parameter(Mandatory)][string]$SetupPath,
    [Parameter(Mandatory)][string]$ExpectedVersion,
    [Parameter(Mandatory)][string]$OutDir,
    [int]$AliveSeconds = 20
)
. (Join-Path $PSScriptRoot 'Common.ps1')
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
try {
    Clear-Install
    if ($SetupPath -match '^https?://') {
        $local = Join-Path ([IO.Path]::GetTempPath()) 'ScreenPinNotes-win-Setup.exe'
        Write-Step "Downloading $SetupPath (anonymous)"
        Invoke-WebRequest -Uri $SetupPath -OutFile $local -UseBasicParsing
        $SetupPath = $local
    }
    Install-Setup $SetupPath
    Assert-Version (Get-InstalledVersion 'fresh install') $ExpectedVersion 'fresh install'
    Assert-AppStaysAlive $AliveSeconds 'fresh install'
    @{ check = 'fresh-install'; ok = $true; version = $ExpectedVersion } | ConvertTo-Json |
        Set-Content (Join-Path $OutDir 'fresh-install.json')
}
catch {
    @{ check = 'fresh-install'; ok = $false; error = $_.Exception.Message } | ConvertTo-Json |
        Set-Content (Join-Path $OutDir 'fresh-install.json')
    throw
}
finally {
    Stop-App
    Save-Logs $OutDir 'fresh-install'
}
