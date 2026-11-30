param(
    [string] $BaseUrl = 'http://localhost:5080'
)

$ErrorActionPreference = 'Stop'
$base = $BaseUrl.TrimEnd('/')
$health = Invoke-RestMethod -Method Get -Uri "$base/health"
if ($health.status -ne 'ok') { throw 'The health endpoint did not return status=ok.' }

$plansResponse = Invoke-WebRequest -UseBasicParsing -Method Get -Uri "$base/api/v1/commercial/plans" -Headers @{
    'Accept-Language' = 'en'
}
$plans = @($plansResponse.Content | ConvertFrom-Json)
if ($plans.Count -ne 3) { throw "Expected three plans, received $($plans.Count)." }

$openApi = Invoke-RestMethod -Method Get -Uri "$base/openapi/v1.json"
$paths = @($openApi.paths.PSObject.Properties.Name)
if ($paths -notcontains '/api/v1/stripe/webhook') {
    throw 'OpenAPI does not expose /api/v1/stripe/webhook.'
}

Write-Host 'PASS health endpoint'
Write-Host 'PASS three server-controlled plans'
Write-Host 'PASS Stripe webhook in OpenAPI'
