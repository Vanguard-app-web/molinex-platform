[CmdletBinding()]
param([string]$WorkDirectory)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
if (-not $WorkDirectory) {
    $WorkDirectory = Join-Path ([IO.Path]::GetTempPath()) ('molinex-iam-security-' + [guid]::NewGuid().ToString('N'))
}
[void][IO.Directory]::CreateDirectory($WorkDirectory)
$projectReference = [Security.SecurityElement]::Escape((Join-Path $repoRoot 'Molinex.Platform.csproj'))
$project = @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable></PropertyGroup>
  <ItemGroup><FrameworkReference Include="Microsoft.AspNetCore.App"/><ProjectReference Include="$projectReference"/></ItemGroup>
</Project>
"@
[IO.File]::WriteAllText((Join-Path $WorkDirectory 'SecurityChecks.csproj'), $project)
$checks = @'
using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Aggregates;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.ValueObjects;

var passed = 0;
void Check(string name, Action action) { action(); passed++; Console.WriteLine($"PASS {name}"); }
void Require(bool condition) { if (!condition) throw new Exception("Regression assertion failed."); }
User Member(string role = "ADMINISTRATOR") => User.Register(new EmailAddress("security@example.test"), "already-hashed-value", " Test Member ", role, 7);

Check("roles expose distinct administrator operator and technician permissions", () => {
    Require(RolePermissions.For("ADMINISTRATOR").Contains("MANAGE_USERS"));
    Require(!RolePermissions.For("PRODUCTION_OPERATOR").Contains("MANAGE_MAINTENANCE"));
    Require(RolePermissions.For("MAINTENANCE_TECHNICIAN").Contains("MANAGE_MAINTENANCE"));
    Require(RolePermissions.For("UNKNOWN").Length == 0);
});
Check("membership rejects unknown roles and invalid mill identity", () => {
    foreach (var item in new[] { ("ROOT", 7L), ("ADMINISTRATOR", 0L) }) {
        var rejected = false;
        try { User.Register(new EmailAddress("invalid@example.test"), "hash", "Member", item.Item1, item.Item2); }
        catch { rejected = true; }
        Require(rejected);
    }
});
Check("profile normalization preserves mill and hash", () => {
    var user = Member(); user.UpdateProfile(" New Name ", " Lead ", "+51 999 111 222");
    Require(user.FullName == "New Name" && user.JobTitle == "Lead" && user.MillId == 7);
    Require(user.PasswordHash == "already-hashed-value");
});
Check("profile rejects malformed phone numbers", () => {
    var rejected = false; try { Member().UpdateProfile("Member", "", "not a telephone"); } catch { rejected = true; }
    Require(rejected);
});
Check("role changes revoke previously issued token versions", () => {
    var user = Member(); var previous = user.TokenVersion; user.AssignRole("PRODUCTION_OPERATOR");
    Require(user.TokenVersion == previous + 1 && user.Role == "PRODUCTION_OPERATOR");
});
Check("sign out advances session version", () => {
    var user = Member(); var previous = user.TokenVersion; user.EndSessions(); Require(user.TokenVersion == previous + 1);
});
Check("mill requires a valid identity name and location", () => {
    var mill = new RiceMill(7, " Demo mill ", " Lambayeque "); Require(mill.Name == "Demo mill" && mill.Location == "Lambayeque");
    var rejected = false; try { new RiceMill(0, "Mill", "Place"); } catch { rejected = true; } Require(rejected);
});
Console.WriteLine($"RESULT {passed} passed; 0 failed. Domain checks; no database, HTTP or payment performed.");
'@
[IO.File]::WriteAllText((Join-Path $WorkDirectory 'Program.cs'), $checks)
Write-Host "Preserved test workspace: $WorkDirectory"
& dotnet run --project (Join-Path $WorkDirectory 'SecurityChecks.csproj') --nologo
if ($LASTEXITCODE -ne 0) { throw "IAM regression checks failed (exit $LASTEXITCODE)." }
