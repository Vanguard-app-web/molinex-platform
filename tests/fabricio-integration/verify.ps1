param([Parameter(Mandatory = $true)][string] $WorkDirectory)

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
[IO.File]::WriteAllText((Join-Path $WorkDirectory 'FabricioIntegrationChecks.csproj'), $project)

$checks = @'
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Molinex.Platform.AssetAndMaintenanceManagement.Domain.Model.Aggregates;
using Molinex.Platform.AssetAndMaintenanceManagement.Domain.Model.Commands;
using Molinex.Platform.CommercialEngagement.Application.Internal.OutboundServices;
using Molinex.Platform.CommercialEngagement.Domain.Model.Aggregates;
using Molinex.Platform.CommercialEngagement.Domain.Model.ValueObjects;
using Molinex.Platform.CommercialEngagement.Infrastructure.Payments;
using Molinex.Platform.CommercialEngagement.Interfaces.Rest;
using Molinex.Platform.Shared.Infrastructure.Persistence.EntityFrameworkCore.Configuration;

var passed = 0;
void Require(bool condition) { if (!condition) throw new Exception("Assertion failed."); }
void Check(string name, Action action) { action(); passed++; Console.WriteLine($"PASS {name}"); }
async Task CheckAsync(string name, Func<Task> action) { await action(); passed++; Console.WriteLine($"PASS {name}"); }
async Task RejectsAsync(Func<Task> action) { try { await action(); } catch (InvalidOperationException) { return; } throw new Exception("Expected InvalidOperationException."); }
IConfiguration Config(params (string Key, string Value)[] values) => new ConfigurationBuilder()
    .AddInMemoryCollection(values.ToDictionary(pair => pair.Key, pair => (string?)pair.Value)).Build();

var now = DateTimeOffset.Parse("2026-11-30T15:00:00Z");
var webhookSecret = "whsec_integration_test_only";
var signatureAdapter = new StripeSandboxCheckout(new HttpClient(new StaticHandler("{}")),
    Config(("Stripe:WebhookSecret", webhookSecret)), new FixedTimeProvider(now));
Check("Stripe signature accepts the current test timestamp and rejects malformed extremes", () => {
    const string body = "{\"object\":\"event\"}";
    var timestamp = now.ToUnixTimeSeconds().ToString();
    var digest = HMACSHA256.HashData(Encoding.UTF8.GetBytes(webhookSecret), Encoding.UTF8.GetBytes($"{timestamp}.{body}"));
    Require(signatureAdapter.Verify(body, $"t={timestamp},v1={Convert.ToHexString(digest).ToLowerInvariant()}"));
    Require(!signatureAdapter.Verify(body, $"t={long.MinValue},v1={Convert.ToHexString(digest)}"));
    Require(!signatureAdapter.Verify(body, $"t={timestamp},v1=not-hex"));
});

await CheckAsync("checkout is idempotent and accepts only sandbox responses", async () => {
    var observedBearer = false; var observedIdempotency = false;
    var handler = new DelegateHandler(request => {
        observedBearer = request.Headers.Authorization is { Scheme: "Bearer", Parameter: "sk_test_integration" };
        observedIdempotency = request.Headers.Contains("Idempotency-Key");
        return Json(HttpStatusCode.OK, "{\"livemode\":false,\"id\":\"cs_test_1\",\"url\":\"https://checkout.stripe.test/session\"}");
    });
    var adapter = new StripeSandboxCheckout(new HttpClient(handler),
        Config(("Stripe:SecretKey", "sk_test_integration"), ("Frontend:Url", "http://127.0.0.1:5173")),
        new FixedTimeProvider(now));
    var result = await adapter.Create(Guid.NewGuid(), "owner@example.test", "BASIC", default);
    Require(result.Id == "cs_test_1" && observedBearer && observedIdempotency);

    var liveAdapter = new StripeSandboxCheckout(new HttpClient(new StaticHandler(
            "{\"livemode\":true,\"id\":\"cs_live_1\",\"url\":\"https://checkout.stripe.com/session\"}")),
        Config(("Stripe:SecretKey", "sk_test_integration")), new FixedTimeProvider(now));
    await RejectsAsync(() => liveAdapter.Create(Guid.NewGuid(), "owner@example.test", "BASIC", default));
});

await CheckAsync("invalid Stripe subscription timestamps become controlled failures", async () => {
    var adapter = new StripeSandboxCheckout(new HttpClient(new StaticHandler(
            "{\"livemode\":false,\"id\":\"sub_test\",\"status\":\"active\",\"current_period_end\":9223372036854775807}")),
        Config(("Stripe:SecretKey", "rkcs_test_integration")), new FixedTimeProvider(now));
    await RejectsAsync(() => adapter.SubscriptionStatus("sub_test", default));
});

Check("failed and expired checkouts leave the pending state and hide stale URLs", () => {
    var failed = Purchase(); failed.AttachCheckout("failed", "https://checkout.stripe.test/failed");
    Require(failed.FailCheckout(false, now.UtcDateTime));
    Require(failed.State == PurchaseState.PaymentFailed && failed.CheckoutUrl is null);
    var expired = Purchase(); expired.AttachCheckout("expired", "https://checkout.stripe.test/expired");
    Require(expired.FailCheckout(true, now.UtcDateTime));
    Require(expired.State == PurchaseState.Expired && expired.CheckoutUrl is null);
});

Check("old or repeated failures cannot suspend a currently paid subscription", () => {
    var purchase = Purchase(7); purchase.AttachCheckout("checkout", "https://checkout.stripe.test/session");
    var paidAt = now.UtcDateTime;
    purchase.ConfirmPayment("checkout", "subscription", paidAt.AddMonths(1), paidAt);
    Require(!purchase.ReconcileSubscription("canceled", null, paidAt.AddSeconds(-1)));
    Require(purchase.State == PurchaseState.Active);
    Require(purchase.ReconcileSubscription("active", paidAt.AddMonths(2), paidAt.AddSeconds(1)));
    Require(!purchase.ReconcileSubscription("past_due", null, paidAt.AddSeconds(1)));
    Require(purchase.State == PurchaseState.Active && purchase.ActiveUntil == paidAt.AddMonths(2));
});

await CheckAsync("webhook rejects live mode and out-of-range event timestamps without throwing", async () => {
    var live = await Webhook("{\"object\":\"event\",\"livemode\":true,\"created\":1796050800,\"type\":\"ignored\",\"data\":{\"object\":{}}}");
    Require(live is BadRequestObjectResult);
    var extreme = await Webhook("{\"object\":\"event\",\"livemode\":false,\"created\":9223372036854775807,\"type\":\"ignored\",\"data\":{\"object\":{}}}");
    Require(extreme is BadRequestObjectResult);
    var valid = await Webhook("{\"object\":\"event\",\"livemode\":false,\"created\":1796050800,\"type\":\"ignored\",\"data\":{\"object\":{}}}");
    Require(valid is OkResult);
});

Check("EF model applies a mill parameter to scoped reads", () => {
    var mill = new CurrentMillContext(); mill.Set(7);
    var options = new DbContextOptionsBuilder<AppDbContext>()
        .UseMySQL("server=127.0.0.1;database=not_opened;user=none;password=none").Options;
    using var context = new AppDbContext(options, mill);
    var sql = context.Set<Machine>().ToQueryString();
    Require(sql.Contains("MillId", StringComparison.OrdinalIgnoreCase) && sql.Contains("7"));
});

await CheckAsync("mill-scoped writes are rejected without an authenticated mill", async () => {
    var options = new DbContextOptionsBuilder<AppDbContext>()
        .UseMySQL("server=127.0.0.1;database=not_opened;user=none;password=none").Options;
    await using var context = new AppDbContext(options);
    context.Add(new Machine(new RegisterMachineCommand("M-101", "Selector", "MX", "OPERATIONAL", now.UtcDateTime)));
    await RejectsAsync(() => context.SaveChangesAsync());
});

Check("pre-tenant purchases do not require a mill context", () => {
    var options = new DbContextOptionsBuilder<AppDbContext>()
        .UseMySQL("server=127.0.0.1;database=not_opened;user=none;password=none").Options;
    using var context = new AppDbContext(options);
    context.Add(new PlanPurchase("buyer@example.test", "BASIC", "recovery-token", null));
    var enforce = typeof(AppDbContext).GetMethod("EnforceMillIsolation",
        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
    enforce.Invoke(context, null);
});

Check("REST resources expose persisted identifiers as Int64", () => {
    var numericIdentifiers = new (Type Resource, string Property)[] {
        (typeof(Molinex.Platform.IdentityAndAccessManagement.Interfaces.Rest.Resources.MemberResource), "Id"),
        (typeof(Molinex.Platform.IdentityAndAccessManagement.Interfaces.Rest.Resources.SessionResource), "UserId"),
        (typeof(Molinex.Platform.ProductionManagement.Interfaces.Rest.Resources.RawMaterialReceptionResource), "Id"),
        (typeof(Molinex.Platform.ProductionManagement.Interfaces.Rest.Resources.ProductionBatchResource), "ReceptionId"),
        (typeof(Molinex.Platform.ProductionManagement.Interfaces.Rest.Resources.ProductionRecordResource), "BatchId"),
        (typeof(Molinex.Platform.QualityAndYieldControl.Interfaces.Rest.Resources.QualityAssessmentResource), "Id"),
        (typeof(Molinex.Platform.QualityAndYieldControl.Interfaces.Rest.Resources.WasteRecordResource), "ProductionRecordId"),
        (typeof(Molinex.Platform.QualityAndYieldControl.Interfaces.Rest.Resources.YieldIndicatorResource), "ProductionRecordId"),
        (typeof(Molinex.Platform.QualityAndYieldControl.Interfaces.Rest.Resources.RiceCompositionResource), "BatchId"),
        (typeof(Molinex.Platform.AssetAndMaintenanceManagement.Interfaces.Rest.Resources.MachineResource), "Id"),
        (typeof(Molinex.Platform.AssetAndMaintenanceManagement.Interfaces.Rest.Resources.MaintenanceRecordResource), "MachineId"),
        (typeof(Molinex.Platform.CommercialEngagement.Interfaces.Rest.Resources.CommercialInquiryResource), "Id")
    };
    Require(numericIdentifiers.All(identifier =>
        identifier.Resource.GetProperty(identifier.Property)?.PropertyType == typeof(long)));
    Require(typeof(Molinex.Platform.CommercialEngagement.Interfaces.Rest.Resources.PlanResource)
        .GetProperty("Id")?.PropertyType == typeof(string));
    Require(typeof(Molinex.Platform.CommercialEngagement.Interfaces.Rest.Resources.StartedPurchaseResource)
        .GetProperty("Id")?.PropertyType == typeof(Guid));
    var strictJson = new JsonSerializerOptions(JsonSerializerOptions.Web) {
        NumberHandling = JsonNumberHandling.Strict
    };
    var serialized = JsonSerializer.Serialize(
        new Molinex.Platform.ProductionManagement.Interfaces.Rest.Resources.ProductionBatchResource(
            17, "LOT-17", 11, now.UtcDateTime), strictJson);
    Require(serialized.Contains("\"id\":17") && serialized.Contains("\"receptionId\":11"));
    var rejectedQuotedIdentifier = false;
    try {
        JsonSerializer.Deserialize<Molinex.Platform.ProductionManagement.Interfaces.Rest.Resources.CreateProductionBatchResource>(
            "{\"code\":\"LOT-17\",\"receptionId\":\"11\",\"registeredAt\":\"2026-11-30T15:00:00Z\"}",
            strictJson);
    } catch (JsonException) {
        rejectedQuotedIdentifier = true;
    }
    Require(rejectedQuotedIdentifier);
});

Console.WriteLine($"RESULT {passed} passed; 0 failed. Sandbox, lifecycle, webhook validation and tenant-guard checks; no real payment performed.");

PlanPurchase Purchase(long? millId = null) =>
    new("owner@example.test", "BASIC", "private-recovery-token", millId);

async Task<IActionResult> Webhook(string body) {
    var controller = new StripeWebhookController(new AcceptingCheckout(), null!) {
        ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
    };
    controller.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(body));
    controller.Request.Headers["Stripe-Signature"] = "accepted-by-test-double";
    return await controller.Handle(default);
}

static HttpResponseMessage Json(HttpStatusCode status, string json) => new(status) {
    Content = new StringContent(json, Encoding.UTF8, "application/json")
};

sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider {
    public override DateTimeOffset GetUtcNow() => utcNow;
}
sealed class DelegateHandler(Func<HttpRequestMessage, HttpResponseMessage> response) : HttpMessageHandler {
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token) =>
        Task.FromResult(response(request));
}
sealed class StaticHandler(string body) : HttpMessageHandler {
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token) =>
        Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        });
}
sealed class AcceptingCheckout : ISubscriptionCheckout {
    public Task<CheckoutResult> Create(Guid id, string email, string plan, CancellationToken token) => throw new NotSupportedException();
    public Task<DateTime> SubscriptionEnd(string id, CancellationToken token) => throw new NotSupportedException();
    public bool Verify(string body, string signature) => true;
}
'@
[IO.File]::WriteAllText((Join-Path $WorkDirectory 'Program.cs'), $checks)
Write-Host "Preserved test workspace: $WorkDirectory"
& dotnet run --project (Join-Path $WorkDirectory 'FabricioIntegrationChecks.csproj') --nologo
if ($LASTEXITCODE -ne 0) { throw "Fabricio integration checks failed (exit $LASTEXITCODE)." }
