# run.ps1 - one-click start for GameStore (database setup + REST API + Web UI), for Windows PowerShell 5.1+.
# Usage (from the repo root):  .\run.cmd            start (first run asks for the PostgreSQL password)
#                              .\run.cmd -Reset     wipe the demo database back to the seed data, then start
#                              .\run.cmd -SetPassword   ask for the PostgreSQL password again
#                              .\stop.cmd           stop the API and UI started by this script
param(
    [switch]$Reset,
    [switch]$SetPassword,
    [switch]$NoBrowser
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
Set-Location $root

$apiProject = 'src/GameStore.DomainLayer'
$uiProject  = 'src/GameStore.PresentationLayer'
$dalProject = 'src/GameStore.DataAccessLayer'
$apiUrl = 'http://localhost:5080'
$uiUrl  = 'http://localhost:5090'
$localSettings = Join-Path $root "$apiProject/appsettings.Development.local.json"

function Write-Step($text) { Write-Host ""; Write-Host "==> $text" -ForegroundColor Cyan }
function Stop-WithMessage($text) { Write-Host ""; Write-Host $text -ForegroundColor Red; exit 1 }

# True when something accepts TCP connections on localhost:<port>.
function Test-Port($port) {
    $client = New-Object System.Net.Sockets.TcpClient
    try {
        $wait = $client.BeginConnect('127.0.0.1', $port, $null, $null)
        if ($wait.AsyncWaitHandle.WaitOne(1000) -and $client.Connected) { return $true }
        return $false
    } catch { return $false } finally { $client.Close() }
}

# Waits until the URL answers (any HTTP status), up to $seconds.
function Wait-ForUrl($url, $seconds) {
    for ($i = 0; $i -lt $seconds; $i++) {
        try { Invoke-WebRequest -Uri $url -UseBasicParsing -TimeoutSec 2 | Out-Null; return $true }
        catch { if ($_.Exception.Response) { return $true } }
        Start-Sleep -Seconds 1
    }
    return $false
}

# 1. .NET 10 SDK
Write-Step 'Checking .NET 10 SDK'
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Stop-WithMessage "dotnet was not found. Install the .NET 10 SDK, then open a NEW terminal and run again:`n    winget install Microsoft.DotNet.SDK.10"
}
$sdks = (& dotnet --list-sdks) -join "`n"
if ($sdks -notmatch '(?m)^10\.') {
    Stop-WithMessage "The .NET 10 SDK is missing (found:`n$sdks)`nInstall it:  winget install Microsoft.DotNet.SDK.10"
}
Write-Host 'OK'

# 2. PostgreSQL on localhost:5432
Write-Step 'Checking PostgreSQL on localhost:5432'
if (-not (Test-Port 5432)) {
    Stop-WithMessage ("PostgreSQL is not running on localhost:5432.`n" +
        "Install it (remember the password you choose for the 'postgres' user):`n" +
        "    winget install PostgreSQL.PostgreSQL.18`n" +
        "If it is installed but stopped: open 'Services', start 'postgresql-x64-18', then run again.")
}
Write-Host 'OK'

# 3. Connection string in the git-ignored local settings file (the password never goes into git).
if ($SetPassword -or -not (Test-Path $localSettings)) {
    Write-Step 'PostgreSQL password'
    $secure = Read-Host -AsSecureString "Password of the PostgreSQL user 'postgres'"
    # Read the SecureString as plain text once, then wipe the unmanaged copy.
    $bstr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
    try { $plain = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($bstr) }
    finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr) }
    # DbConnectionStringBuilder quotes special characters (; = ") in the password correctly.
    $builder = New-Object System.Data.Common.DbConnectionStringBuilder
    $builder['Host'] = 'localhost'; $builder['Port'] = '5432'; $builder['Database'] = 'gamestore'
    $builder['Username'] = 'postgres'; $builder['Password'] = $plain
    $json = @{ ConnectionStrings = @{ GameStore = $builder.ConnectionString } } | ConvertTo-Json
    [IO.File]::WriteAllText($localSettings, $json, (New-Object System.Text.UTF8Encoding($false)))
    Write-Host "Saved to $apiProject/appsettings.Development.local.json (git-ignored)."
}

# 4. Ports must be free (an old run may still be open).
foreach ($port in 5080, 5090) {
    if (Test-Port $port) {
        Stop-WithMessage "Port $port is already in use (GameStore may already be running). Run .\stop.cmd first, or close the old 'GameStore API' / 'GameStore UI' windows."
    }
}

# 5. Build once, so the API and UI windows can start without building in parallel.
Write-Step 'Restoring tools and building'
& dotnet tool restore | Out-Null
if ($LASTEXITCODE -ne 0) { Stop-WithMessage 'dotnet tool restore failed (is there internet access for NuGet?).' }
& dotnet build GameStore.sln --nologo -v q
if ($LASTEXITCODE -ne 0) { Stop-WithMessage 'Build failed: see the errors above.' }

# 6. Database: create/upgrade it with the migrations (and the seed data). -Reset drops it first.
if ($Reset) {
    Write-Step 'Resetting the demo database (drop)'
    & dotnet ef database drop --force --project $dalProject --startup-project $apiProject
    if ($LASTEXITCODE -ne 0) { Stop-WithMessage 'Could not drop the database (wrong password? run .\run.cmd -SetPassword).' }
}
Write-Step 'Applying database migrations'
& dotnet ef database update --project $dalProject --startup-project $apiProject
if ($LASTEXITCODE -ne 0) { Stop-WithMessage 'Database update failed. Wrong password? Run .\run.cmd -SetPassword' }

# 7. Start the API and the UI, each in its own window (close a window to stop it).
Write-Step 'Starting the REST API and the Web UI'
Start-Process powershell -WorkingDirectory $root -ArgumentList '-NoExit', '-Command',
    "`$Host.UI.RawUI.WindowTitle = 'GameStore API (port 5080)'; dotnet run --no-build --project $apiProject"
Start-Process powershell -WorkingDirectory $root -ArgumentList '-NoExit', '-Command',
    "`$Host.UI.RawUI.WindowTitle = 'GameStore UI (port 5090)'; dotnet run --no-build --project $uiProject"

if (-not (Wait-ForUrl "$apiUrl/api/genres" 60)) { Stop-WithMessage 'The API did not start within 60 s: look at the "GameStore API" window.' }
if (-not (Wait-ForUrl $uiUrl 60)) { Stop-WithMessage 'The UI did not start within 60 s: look at the "GameStore UI" window.' }

Write-Host ""
Write-Host "GameStore is running:" -ForegroundColor Green
Write-Host "  Web UI      $uiUrl"
Write-Host "  REST API    $apiUrl   (Scalar UI: $apiUrl/scalar)"
Write-Host "  .http demo  src/GameStore.DomainLayer/GameStore.DomainLayer.http (needs a fresh DB: .\run.cmd -Reset)"
Write-Host "Stop: .\stop.cmd (or close the two GameStore windows)."
if (-not $NoBrowser) { Start-Process $uiUrl }
