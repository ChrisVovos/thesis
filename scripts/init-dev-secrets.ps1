<#
.SYNOPSIS
    Generates the development secrets the API needs and stores them with dotnet user-secrets.

.DESCRIPTION
    The repository deliberately contains no signing key, no administrator password and no Anthropic
    API key. This script generates strong values for the first two, writes them to the per-developer
    secret store outside the repository, and prints the administrator credentials once so they can be
    recorded in a password manager.

    The Anthropic API key cannot be generated; it comes from the Anthropic Console. Pass it with
    -AnthropicApiKey, now or on a later run. The API validates the key at start-up and refuses to run
    without one, so the script says so when it is still missing.

    Run it again with -Force to rotate the generated values.
#>
[CmdletBinding()]
param(
    [switch]$Force,

    # The Anthropic Console API key used for AI marking of essay responses.
    [string]$AnthropicApiKey
)

$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot '..\src\ItemAuthoring.Api\ItemAuthoring.Api.csproj' | Resolve-Path

function New-RandomSecret {
    param([int]$ByteCount = 48)
    $bytes = [byte[]]::new($ByteCount)
    [System.Security.Cryptography.RandomNumberGenerator]::Fill($bytes)
    return [Convert]::ToBase64String($bytes)
}

function Write-AnthropicKeyHint {
    param([bool]$Present)
    if ($Present) {
        return
    }

    Write-Host ''
    Write-Host 'AI marking needs an Anthropic API key before the API will start. Supply it with:' -ForegroundColor Yellow
    Write-Host "  ./scripts/init-dev-secrets.ps1 -AnthropicApiKey '<<ANTHROPIC_API_KEY>>'"
    Write-Host 'or directly with:'
    Write-Host "  dotnet user-secrets set 'Anthropic:ApiKey' '<<ANTHROPIC_API_KEY>>' --project src/ItemAuthoring.Api"
}

$existing = & dotnet user-secrets list --project $project 2>$null
if ($LASTEXITCODE -ne 0) {
    & dotnet user-secrets init --project $project | Out-Null
    $existing = ''
}

if ($AnthropicApiKey) {
    & dotnet user-secrets set 'Anthropic:ApiKey' $AnthropicApiKey --project $project | Out-Null
    Write-Host 'Anthropic API key written to the user secret store.' -ForegroundColor Green
}
$hasAnthropicKey = [bool]$AnthropicApiKey -or ($existing -match 'Anthropic:ApiKey')

if (($existing -match 'Jwt:SigningKey') -and -not $Force) {
    Write-Host 'Development secrets already exist. Re-run with -Force to rotate them.'
    Write-AnthropicKeyHint -Present $hasAnthropicKey
    return
}

$signingKey = New-RandomSecret -ByteCount 48
# The administrator password must satisfy the platform password policy: 12+ characters with an
# upper case letter, a lower case letter, a digit and a symbol.
$administratorPassword = 'Aa1!' + (New-RandomSecret -ByteCount 12)

& dotnet user-secrets set 'Jwt:SigningKey' $signingKey --project $project | Out-Null
& dotnet user-secrets set 'Seed:AdministratorPassword' $administratorPassword --project $project | Out-Null

Write-Host ''
Write-Host 'Development secrets written to the user secret store.' -ForegroundColor Green
Write-Host 'Administrator e-mail    : administrator@itemauthoring.local'
Write-Host "Administrator password  : $administratorPassword"
Write-Host ''
Write-Host 'Record the password now; it is not stored anywhere else in plain text.' -ForegroundColor Yellow
Write-AnthropicKeyHint -Present $hasAnthropicKey
