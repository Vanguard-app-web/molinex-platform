param(
    [Parameter(Mandatory = $true)]
    [string] $WorkDirectory,
    [string] $DatabaseName = 'molinex_fabricio_integration_20261130'
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$secretOutput = & dotnet user-secrets list --project $repoRoot 2>$null
$connectionLine = $secretOutput | Where-Object {
    $_ -match '^ConnectionStrings:DefaultConnection\s*='
} | Select-Object -First 1
if (-not $connectionLine) { throw 'Configure a local DefaultConnection in .NET User Secrets first.' }

$connection = ($connectionLine -split '\s+=\s+', 2)[1]
$serverMatch = [regex]::Match($connection, '(?i)(?:server|host|data source)\s*=\s*([^;]+)')
if (-not $serverMatch.Success -or $serverMatch.Groups[1].Value.Trim() -notin @('localhost', '127.0.0.1', '::1')) {
    throw 'Persistence verification refuses non-local database servers.'
}
$isolated = if ($connection -match '(?i)(?:database|initial catalog)\s*=') {
    [regex]::Replace($connection, '(?i)(database|initial catalog)\s*=\s*[^;]*', "`$1=$DatabaseName")
} else {
    $connection.TrimEnd(';') + ";database=$DatabaseName"
}

New-Item -ItemType Directory -Force -Path $WorkDirectory | Out-Null
$reference = [System.Security.SecurityElement]::Escape((Join-Path $repoRoot 'Molinex.Platform.csproj'))
$project = @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable></PropertyGroup>
  <ItemGroup><ProjectReference Include="$reference" /><FrameworkReference Include="Microsoft.AspNetCore.App" /></ItemGroup>
</Project>
"@
[IO.File]::WriteAllText((Join-Path $WorkDirectory 'LocalMySqlChecks.csproj'), $project)
$program = @'
using Microsoft.EntityFrameworkCore;
using Molinex.Platform.AssetAndMaintenanceManagement.Domain.Model.Aggregates;
using Molinex.Platform.AssetAndMaintenanceManagement.Domain.Model.Commands;
using Molinex.Platform.AssetAndMaintenanceManagement.Domain.Model.ValueObjects;
using Molinex.Platform.Shared.Infrastructure.Persistence.EntityFrameworkCore.Configuration;

var connection = Environment.GetEnvironmentVariable("MOLINEX_TEST_CONNECTION")
                 ?? throw new InvalidOperationException("Missing isolated test connection.");
var options = new DbContextOptionsBuilder<AppDbContext>().UseMySQL(connection).Options;
var code = "M-" + Guid.NewGuid().ToString("N")[..12].ToUpperInvariant();
var machineCode = new MachineCode(code);

var mill701 = new CurrentMillContext(); mill701.Set(701);
await using (var writer = new AppDbContext(options, mill701)) {
    writer.Add(new Machine(new RegisterMachineCommand(code, "Rice selector", "MX-701", "OPERATIONAL", DateTime.UtcNow)));
    await writer.SaveChangesAsync();
}

var mill702 = new CurrentMillContext(); mill702.Set(702);
await using (var otherMill = new AppDbContext(options, mill702)) {
    if (await otherMill.Set<Machine>().AnyAsync(machine => machine.Code == machineCode))
        throw new Exception("Cross-mill read exposed another mill's machine.");
}

await using (var ownerMill = new AppDbContext(options, mill701)) {
    if (!await ownerMill.Set<Machine>().AnyAsync(machine => machine.Code == machineCode))
        throw new Exception("Persisted machine was not visible to its owner mill.");
}

Console.WriteLine("PASS MySQL persistence and cross-mill read isolation on the independent local schema.");
'@
[IO.File]::WriteAllText((Join-Path $WorkDirectory 'Program.cs'), $program)

$env:MOLINEX_TEST_CONNECTION = $isolated
try {
    & dotnet run --project (Join-Path $WorkDirectory 'LocalMySqlChecks.csproj') --nologo
    if ($LASTEXITCODE -ne 0) { throw "Local MySQL checks failed (exit $LASTEXITCODE)." }
} finally {
    Remove-Item Env:MOLINEX_TEST_CONNECTION -ErrorAction SilentlyContinue
}
