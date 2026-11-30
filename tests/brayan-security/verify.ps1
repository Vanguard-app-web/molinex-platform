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
using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Commands;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Repositories;
using Molinex.Platform.IdentityAndAccessManagement.Application.Internal.CommandServices;
using Molinex.Platform.IdentityAndAccessManagement.Application.Internal.OutboundServices;

var passed = 0;
void Check(string name, Action action) { action(); passed++; Console.WriteLine($"PASS {name}"); }
void Require(bool condition) { if (!condition) throw new Exception("Regression assertion failed."); }
async Task CheckAsync(string name, Func<Task> action) { await action(); passed++; Console.WriteLine($"PASS {name}"); }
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
await CheckAsync("last administrator cannot be demoted", async () => {
    var repo = new MemoryUsers(); await repo.AddAsync(Member());
    var result = await new MembershipCommandService(repo, new TestHashing()).Handle(new AssignMemberRoleCommand(1, "PRODUCTION_OPERATOR"), default);
    Require(result.IsFailure && result.Error.Code == "LAST_ADMINISTRATOR" && repo.Users[0].Role == "ADMINISTRATOR");
});
await CheckAsync("another mill administrator does not permit demoting the last local administrator", async () => {
    var repo = new MemoryUsers(); await repo.AddAsync(Member());
    await repo.AddAsync(User.Register(new EmailAddress("other@example.test"), "hash", "Other", "ADMINISTRATOR", 8));
    var result = await new MembershipCommandService(repo, new TestHashing()).Handle(new AssignMemberRoleCommand(1, "MAINTENANCE_TECHNICIAN"), default);
    Require(result.IsFailure && repo.Users[0].TokenVersion == 0);
});
await CheckAsync("role changes are allowed when another administrator remains in the same mill", async () => {
    var repo = new MemoryUsers(); await repo.AddAsync(Member());
    await repo.AddAsync(User.Register(new EmailAddress("second@example.test"), "hash", "Second", "ADMINISTRATOR", 7));
    var result = await new MembershipCommandService(repo, new TestHashing()).Handle(new AssignMemberRoleCommand(1, "MAINTENANCE_TECHNICIAN"), default);
    Require(result.IsSuccess && repo.Users[0].TokenVersion == 1);
});
await CheckAsync("member registration hashes password and preserves the specified mill", async () => {
    var repo = new MemoryUsers();
    var result = await new MembershipCommandService(repo, new TestHashing()).Handle(new RegisterMemberCommand("member@example.test", "Example-pass-123", "Member", "PRODUCTION_OPERATOR", 7), default);
    Require(result.IsSuccess && repo.Users.Single().PasswordHash == "test-hash" && repo.Users[0].MillId == 7);
});
await CheckAsync("duplicate member email is rejected without creating another account", async () => {
    var repo = new MemoryUsers(); await repo.AddAsync(Member());
    var result = await new MembershipCommandService(repo, new TestHashing()).Handle(new RegisterMemberCommand("security@example.test", "Example-pass-123", "Member", "PRODUCTION_OPERATOR", 7), default);
    Require(result.IsFailure && result.Error.Code == "DUPLICATE_EMAIL" && repo.Users.Count == 1);
});
await CheckAsync("updating a missing member returns not found", async () => {
    var result = await new MembershipCommandService(new MemoryUsers(), new TestHashing()).Handle(new UpdateMemberCommand(99, "Member", "", ""), default);
    Require(result.IsFailure && result.Error.Code == "USER_NOT_FOUND");
});
Console.WriteLine($"RESULT {passed} passed; 0 failed. Domain and application checks with in-memory repositories; no database, HTTP or payment performed.");

sealed class TestHashing : IHashingService {
    public string HashPassword(string password) => "test-hash";
    public bool VerifyPassword(string password, string hash) => hash == "test-hash";
}
sealed class MemoryUsers : IUserRepository {
    public List<User> Users { get; } = [];
    public Task AddAsync(User user, CancellationToken token = default) {
        typeof(User).GetProperty(nameof(User.Id))!.SetValue(user, new UserId(Users.Count + 1)); Users.Add(user); return Task.CompletedTask;
    }
    public Task<User?> FindByIdAsync(long id, CancellationToken token = default) => Task.FromResult(Users.FirstOrDefault(u => u.Id.Value == id));
    public Task<User?> FindByIdAsNoTrackingAsync(long id, CancellationToken token = default) => FindByIdAsync(id, token);
    public Task<bool> ExistsByIdAsync(long id, CancellationToken token = default) => Task.FromResult(Users.Any(u => u.Id.Value == id));
    public Task<User?> FindByEmailAsync(EmailAddress email, CancellationToken token = default) => Task.FromResult(Users.FirstOrDefault(u => u.Email == email));
    public Task<bool> AnyAsync(CancellationToken token = default) => Task.FromResult(Users.Count > 0);
    public Task<IReadOnlyList<User>> ListAsync(CancellationToken token = default) => Task.FromResult<IReadOnlyList<User>>(Users.ToArray());
}
'@
[IO.File]::WriteAllText((Join-Path $WorkDirectory 'Program.cs'), $checks)
Write-Host "Preserved test workspace: $WorkDirectory"
& dotnet run --project (Join-Path $WorkDirectory 'SecurityChecks.csproj') --nologo
if ($LASTEXITCODE -ne 0) { throw "IAM regression checks failed (exit $LASTEXITCODE)." }
