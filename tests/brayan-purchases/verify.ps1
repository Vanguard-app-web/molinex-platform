param([Parameter(Mandatory = $true)][string]$WorkDirectory)
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
New-Item -ItemType Directory -Force -Path $WorkDirectory | Out-Null
$reference = [System.Security.SecurityElement]::Escape((Join-Path $repoRoot 'Molinex.Platform.csproj'))
$project = @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable></PropertyGroup>
  <ItemGroup><ProjectReference Include="$reference" /><FrameworkReference Include="Microsoft.AspNetCore.App" /></ItemGroup>
</Project>
"@
[IO.File]::WriteAllText((Join-Path $WorkDirectory 'PurchaseChecks.csproj'), $project)
$checks = @'
using Molinex.Platform.CommercialEngagement.Domain.Model.Aggregates;
using Molinex.Platform.CommercialEngagement.Domain.Model.ValueObjects;

var passed = 0;
void Require(bool ok) { if (!ok) throw new Exception("Assertion failed."); }
void Check(string name, Action action) { action(); passed++; Console.WriteLine($"PASS {name}"); }
void Rejected(Action action) { var rejected = false; try { action(); } catch (InvalidOperationException) { rejected = true; } Require(rejected); }
PlanPurchase Purchase(long? mill = null) => new(" Buyer@Example.Test ", "BASIC", "synthetic-private-recovery-token", mill);

Check("purchase stores only a recovery hash", () => {
    var purchase = Purchase();
    Require(purchase.TokenHash.Length == 64 && purchase.TokenHash != "synthetic-private-recovery-token");
    Require(purchase.Owns("synthetic-private-recovery-token") && !purchase.Owns("incorrect-token"));
    Require(purchase.Email == "buyer@example.test" && purchase.State == PurchaseState.PendingPayment);
});
Check("pending purchase cannot register a mill", () => Rejected(() => Purchase().Claim(7)));
Check("payment confirmation requires the associated checkout", () => {
    var purchase = Purchase(); purchase.AttachCheckout("checkout-test", "https://example.test/checkout");
    Rejected(() => purchase.ConfirmPayment("wrong-checkout", "subscription-test", DateTime.UtcNow.AddDays(30)));
    Require(purchase.State == PurchaseState.PendingPayment);
});
Check("paid purchase can be claimed exactly once", () => {
    var purchase = Purchase(); purchase.AttachCheckout("checkout-test", "https://example.test/checkout");
    purchase.ConfirmPayment("checkout-test", "subscription-test", DateTime.UtcNow.AddDays(30));
    Require(purchase.State == PurchaseState.Paid && purchase.MillId == null);
    purchase.Claim(7); Require(purchase.State == PurchaseState.Active && purchase.MillId == 7);
    Rejected(() => purchase.Claim(8)); Require(purchase.MillId == 7);
});
Check("existing mill payment activates its subscription", () => {
    var purchase = Purchase(7); purchase.AttachCheckout("checkout-test", "https://example.test/checkout");
    purchase.ConfirmPayment("checkout-test", "subscription-test", DateTime.UtcNow.AddDays(30));
    Require(purchase.State == PurchaseState.Active && purchase.MillId == 7);
    Rejected(() => purchase.AttachCheckout("replacement", "https://example.test/replacement"));
});
Check("suspension does not preserve active access state", () => {
    var purchase = Purchase(7); purchase.AttachCheckout("checkout-test", "https://example.test/checkout");
    purchase.ConfirmPayment("checkout-test", "subscription-test", DateTime.UtcNow.AddDays(30));
    purchase.Suspend(); Require(purchase.State == PurchaseState.Suspended);
});
Check("purchase state codes round trip and reject unknown states", () => {
    foreach (var state in Enum.GetValues<PurchaseState>()) Require(PurchaseStateCodes.FromCode(state.ToCode()) == state);
    Rejected(() => PurchaseStateCodes.FromCode("UNKNOWN"));
});
Check("catalog defines three server controlled plans", () => {
    Require(PlanDefinition.Catalog.Length == 3 && PlanDefinition.Find("BASIC")!.Amount == 99m);
    Require(PlanDefinition.Catalog.All(p => p.Currency == "PEN" && p.Amount > 0) && PlanDefinition.Find("UNKNOWN") == null);
});
Console.WriteLine($"RESULT {passed} passed; 0 failed. In-memory domain checks; no database, HTTP, Stripe or payment performed.");
'@
[IO.File]::WriteAllText((Join-Path $WorkDirectory 'Program.cs'), $checks)
Write-Host "Preserved test workspace: $WorkDirectory"
& dotnet run --project (Join-Path $WorkDirectory 'PurchaseChecks.csproj') --nologo
if ($LASTEXITCODE -ne 0) { throw "Purchase regression checks failed (exit $LASTEXITCODE)." }
