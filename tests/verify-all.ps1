param(
    [string] $WorkRoot = (Join-Path ([IO.Path]::GetTempPath()) ("molinex-apweb-" + [Guid]::NewGuid().ToString('N'))),
    [switch] $IncludeLocalMySql
)

$ErrorActionPreference = 'Stop'
$testsRoot = $PSScriptRoot
New-Item -ItemType Directory -Force -Path $WorkRoot | Out-Null
& (Join-Path $testsRoot 'brayan-security\verify.ps1')
& (Join-Path $testsRoot 'brayan-purchases\verify.ps1') -WorkDirectory (Join-Path $WorkRoot 'purchases')
& (Join-Path $testsRoot 'fabricio-integration\verify.ps1') -WorkDirectory (Join-Path $WorkRoot 'fabricio')
if ($IncludeLocalMySql) {
    & (Join-Path $testsRoot 'fabricio-integration\verify-local-mysql.ps1') `
        -WorkDirectory (Join-Path $WorkRoot 'mysql')
}
Write-Host "PASS complete backend verification. Preserved workspaces: $WorkRoot"
