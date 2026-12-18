# Local setup for LeafLine.
# Stores settings in .NET user secrets (outside the repo), then applies the database migrations.
# Secrets are typed at the prompts. Nothing secret is written in this file.
#
# Run from anywhere:  .\run-local.ps1
# Requires: PostgreSQL running on localhost:5432 and a user with rights to create a database.

$ErrorActionPreference = 'Stop'
Set-Location -Path $PSScriptRoot

function Read-PlainSecret {
    param([string]$Prompt)
    $secure = Read-Host -Prompt $Prompt -AsSecureString
    $ptr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
    try {
        return [Runtime.InteropServices.Marshal]::PtrToStringBSTR($ptr)
    }
    finally {
        [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ptr)
    }
}

function Invoke-Checked {
    param([string[]]$Command)
    & dotnet @Command
    if ($LASTEXITCODE -ne 0) {
        throw "Command failed (exit $LASTEXITCODE): dotnet $($Command -join ' ')"
    }
}

# 1. Database connection. Set first, because the migration step needs it.
$pgPassword = Read-PlainSecret "PostgreSQL password for user 'postgres'"
$connection = "Host=localhost;Port=5432;Database=leafline_dev;Username=postgres;Password=$pgPassword"
Invoke-Checked @('user-secrets', 'set', 'ConnectionStrings:DefaultConnection', $connection)

# 2. Store admin account (both values are needed together).
$adminEmail = Read-Host "Store admin email (leave blank to skip)"
if (-not [string]::IsNullOrWhiteSpace($adminEmail)) {
    $adminPassword = Read-PlainSecret "Store admin password"
    Invoke-Checked @('user-secrets', 'set', 'Seed:AdminEmail', $adminEmail)
    Invoke-Checked @('user-secrets', 'set', 'Seed:AdminPassword', $adminPassword)

    # An admin with this email may already exist from an earlier run, with a different password.
    # Startup only applies the password to an existing admin when this flag is set.
    $resetAnswer = Read-Host "If this admin already exists, change its password to the one above on next start? (y/N)"
    if ($resetAnswer -match '^(y|yes)$') {
        Invoke-Checked @('user-secrets', 'set', 'Seed:ResetAdminPassword', 'true')
        Write-Host "Reset flag set. After the next 'dotnet run', remove it with: dotnet user-secrets remove ""Seed:ResetAdminPassword""" -ForegroundColor Yellow
    }
    else {
        # Make sure an old reset flag does not reset the admin password on every start.
        & dotnet user-secrets remove 'Seed:ResetAdminPassword' | Out-Null
    }
}

# 3. Demo shopper account (optional).
$demoPassword = Read-PlainSecret "Demo customer password (leave blank to skip)"
if (-not [string]::IsNullOrWhiteSpace($demoPassword)) {
    Invoke-Checked @('user-secrets', 'set', 'Seed:DemoCustomerPassword', $demoPassword)
}

# 4. PayPal Sandbox credentials (optional until checkout is switched to PayPal).
$paypalId = Read-Host "PayPal Sandbox client ID (leave blank to skip)"
if (-not [string]::IsNullOrWhiteSpace($paypalId)) {
    $paypalSecret = Read-PlainSecret "PayPal Sandbox client secret"
    Invoke-Checked @('user-secrets', 'set', 'PayPal:ClientId', $paypalId)
    Invoke-Checked @('user-secrets', 'set', 'PayPal:ClientSecret', $paypalSecret)
}

# 5. Remove settings from older versions of this script that the app does not read.
#    The AdminUser:* entries held a password, so removing them matters.
foreach ($unused in @('AdminUser:Password', 'AdminUser:EmailId', 'AdminUser:EmaildId', 'ConnectionString:DefaultConnection')) {
    & dotnet user-secrets remove $unused | Out-Null
}

# 6. Apply the existing migrations. This does not create new migrations.
Invoke-Checked @('ef', 'database', 'update')

Write-Host ""
Write-Host "Database is up to date. Start the app with:  dotnet run" -ForegroundColor Green


Invoke-Checked @('build')
Invoke-Checked @('run')