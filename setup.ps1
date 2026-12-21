<#
.SYNOPSIS
    One-time local setup for the Tazkarti API.

.DESCRIPTION
    1. Checks that the .NET SDK is installed.
    2. Restores the local EF Core CLI tool.
    3. Creates any missing .NET User Secrets:
       - Jwt:SigningKey (random 48-byte key, never printed)
       - ConnectionStrings:TazkartiDb (LocalDB default, only if no connection string is configured)
       - AdminBootstrap:Email / AdminBootstrap:Password (optional, asked interactively)
    4. Starts SQL Server LocalDB if it is installed.
    5. Applies the EF Core migrations.

    Safe to run more than once: existing secrets are never overwritten.
    On Windows, run setup.cmd if PowerShell blocks scripts.

.EXAMPLE
    .\setup.ps1
    .\setup.ps1 -AdminEmail admin@tazkarti.com
    .\setup.ps1 -SkipDatabase
#>
param(
    [string]$AdminEmail,
    [switch]$SkipDatabase
)

$ErrorActionPreference = 'Stop'
Set-Location -Path $PSScriptRoot

function Write-Step([string]$Message) { Write-Host "`n==> $Message" -ForegroundColor Cyan }
function Write-Done([string]$Message) { Write-Host "    $Message" -ForegroundColor Green }

function Invoke-Checked {
    param([string]$File, [string[]]$Arguments)
    & $File @Arguments
    if ($LASTEXITCODE -ne 0) { throw "'$File $($Arguments -join ' ')' failed with exit code $LASTEXITCODE." }
}

Write-Step 'Checking the .NET SDK'
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw '.NET SDK not found. Install the .NET 10 SDK from https://dotnet.microsoft.com/download and run this script again.'
}
$sdks = (& dotnet --list-sdks) -join "`n"
if ($sdks -notmatch '(?m)^10\.') {
    Write-Warning 'The .NET 10 SDK was not found. This project targets net10.0; install it if the build fails.'
}
Write-Done 'dotnet found.'

Write-Step 'Restoring local .NET tools (EF Core CLI)'
Invoke-Checked dotnet @('tool', 'restore')

Write-Step 'Checking user secrets'
$secretLines = @(& dotnet user-secrets list 2>$null)
function Test-Secret([string]$Name) {
    return [bool]($secretLines | Where-Object { $_ -like "$Name = *" })
}

if (Test-Secret 'Jwt:SigningKey') {
    Write-Done 'Jwt:SigningKey already set.'
} else {
    $bytes = New-Object byte[] 48
    [System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
    Invoke-Checked dotnet @('user-secrets', 'set', 'Jwt:SigningKey', [Convert]::ToBase64String($bytes)) | Out-Null
    Write-Done 'Generated a new Jwt:SigningKey (not shown).'
}

$devSettings = Join-Path $PSScriptRoot 'appsettings.Development.json'
$hasDevConnection = (Test-Path $devSettings) -and ((Get-Content $devSettings -Raw) -match '"TazkartiDb"')
if ((Test-Secret 'ConnectionStrings:TazkartiDb') -or $hasDevConnection) {
    Write-Done 'Database connection string already configured.'
} else {
    $localDb = 'Server=(localdb)\MSSQLLocalDB;Database=TazkartiDb;Trusted_Connection=True;TrustServerCertificate=True'
    Invoke-Checked dotnet @('user-secrets', 'set', 'ConnectionStrings:TazkartiDb', $localDb) | Out-Null
    Write-Done 'Set ConnectionStrings:TazkartiDb to SQL Server LocalDB.'
}

if (Test-Secret 'AdminBootstrap:Email') {
    Write-Done 'Admin account already configured.'
} else {
    $email = if ($AdminEmail) { $AdminEmail } else { Read-Host 'Admin email to create (press Enter to skip)' }
    if ($email) {
        $securePassword = Read-Host 'Admin password (8+ characters, with an uppercase letter and a digit)' -AsSecureString
        $password = [System.Net.NetworkCredential]::new('', $securePassword).Password
        if ($password.Length -lt 8 -or $password -cnotmatch '[A-Z]' -or $password -notmatch '\d') {
            throw 'The admin password needs at least 8 characters, an uppercase letter and a digit.'
        }
        Invoke-Checked dotnet @('user-secrets', 'set', 'AdminBootstrap:Email', $email.Trim()) | Out-Null
        Invoke-Checked dotnet @('user-secrets', 'set', 'AdminBootstrap:Password', $password) | Out-Null
        Write-Done "Admin $($email.Trim()) will be created the next time the API starts."
    } else {
        Write-Done 'Skipped. You can run this script again later to add an admin.'
    }
}

if (Get-Command sqllocaldb -ErrorAction SilentlyContinue) {
    Write-Step 'Starting SQL Server LocalDB'
    & sqllocaldb start MSSQLLocalDB | Out-Null
    Write-Done 'LocalDB is running.'
}

if (-not $SkipDatabase) {
    Write-Step 'Applying database migrations'
    Invoke-Checked dotnet @('tool', 'run', 'dotnet-ef', '--', 'database', 'update')
    Write-Done 'Database is up to date.'
}

Write-Host "`nSetup complete. Start the API with:" -ForegroundColor Green
Write-Host '    dotnet run --launch-profile http'
