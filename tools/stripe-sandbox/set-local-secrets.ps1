param(
    [Parameter(Mandatory = $true)]
    [string] $SettingsFile
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$resolved = (Resolve-Path -LiteralPath $SettingsFile).Path
$settings = Get-Content -LiteralPath $resolved -Raw | ConvertFrom-Json
$required = @(
    'ConnectionStrings:DefaultConnection',
    'TokenSettings:Secret',
    'Stripe:SecretKey',
    'Stripe:WebhookSecret',
    'Frontend:Url'
)

foreach ($key in $required) {
    $property = $settings.PSObject.Properties[$key]
    if ($null -eq $property -or [string]::IsNullOrWhiteSpace([string]$property.Value) -or
        [string]$property.Value -match 'replace_me|replace_with') {
        throw "Complete the private setting '$key' before loading it."
    }
}

$stripeKey = [string]$settings.PSObject.Properties['Stripe:SecretKey'].Value
if ($stripeKey -notmatch '^(sk_test_|rk_test_|rkcs_test_)') {
    throw 'Stripe:SecretKey must be a Stripe sandbox credential.'
}
if ([string]$settings.PSObject.Properties['Stripe:WebhookSecret'].Value -notmatch '^whsec_') {
    throw 'Stripe:WebhookSecret must belong to the local listener or configured test endpoint.'
}

foreach ($property in $settings.PSObject.Properties) {
    & dotnet user-secrets set $property.Name ([string]$property.Value) --project $repoRoot | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "Could not store '$($property.Name)' in .NET User Secrets." }
}

Write-Host "Loaded $($settings.PSObject.Properties.Count) local settings into .NET User Secrets. No values were printed."
