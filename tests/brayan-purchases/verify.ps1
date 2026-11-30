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
using Molinex.Platform.CommercialEngagement.Domain.Model.Commands;
using Molinex.Platform.CommercialEngagement.Domain.Repositories;
using Molinex.Platform.CommercialEngagement.Application.Internal.CommandServices;
using Molinex.Platform.CommercialEngagement.Application.Internal.QueryServices;
using Molinex.Platform.CommercialEngagement.Application.Internal.OutboundServices;
using Molinex.Platform.CommercialEngagement.Application.OutboundServices;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Aggregates;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.ValueObjects;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Repositories;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Commands;
using Molinex.Platform.IdentityAndAccessManagement.Application.Internal.CommandServices;
using Molinex.Platform.IdentityAndAccessManagement.Application.Internal.OutboundServices;
using Molinex.Platform.IdentityAndAccessManagement.Application.Internal.QueryServices;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Molinex.Platform.IdentityAndAccessManagement.Infrastructure.Pipeline.Middleware.Attributes;
using Molinex.Platform.IdentityAndAccessManagement.Interfaces.Rest;
using Molinex.Platform.IdentityAndAccessManagement.Interfaces.Rest.Transform;
using Molinex.Platform.IdentityAndAccessManagement.Interfaces.Rest.Resources;
using Molinex.Platform.CommercialEngagement.Interfaces.Rest;
using Molinex.Platform.CommercialEngagement.Interfaces.Rest.Resources;
using Molinex.Platform.CommercialEngagement.Interfaces.Rest.Transform;
using Molinex.Platform.CommercialEngagement.Interfaces.Acl;
using Molinex.Platform.Shared.Infrastructure.Persistence.EntityFrameworkCore.Configuration;
using Factory = Molinex.Platform.Shared.Interfaces.Rest.ProblemDetails.ProblemDetailsFactory;

var passed = 0;
void Require(bool ok) { if (!ok) throw new Exception("Assertion failed."); }
void Check(string name, Action action) { action(); passed++; Console.WriteLine($"PASS {name}"); }
async Task CheckAsync(string name, Func<Task> action) { await action(); passed++; Console.WriteLine($"PASS {name}"); }
void Rejected(Action action) { var rejected = false; try { action(); } catch (InvalidOperationException) { rejected = true; } Require(rejected); }
PlanPurchase Purchase(long? mill = null) => new(" Buyer@Example.Test ", "BASIC", "synthetic-private-recovery-token", mill);
IServiceProvider Services(MemoryPurchases repo) => new ServiceCollection().AddLogging().AddLocalization()
    .AddSingleton<Factory>().AddSingleton<ISubscriptionAccessFacade>(new SubscriptionAccessFacade(repo)).BuildServiceProvider();
MemoryPurchases ActivePlan(string plan = "ENTERPRISE") {
    var repo = new MemoryPurchases(); var purchase = new PlanPurchase("buyer@example.test", plan, "secret", 7);
    purchase.AttachCheckout("checkout", "https://example.test"); purchase.ConfirmPayment("checkout", "subscription", DateTime.UtcNow.AddDays(10)); repo.Items.Add(purchase); return repo;
}
User Role(string role) => User.Register(new EmailAddress("member@example.test"), "hash", "Member", role, 7);
async Task<AuthorizationFilterContext> Authorize(string path, string method, User? user, MemoryPurchases repo) {
    var http = new DefaultHttpContext { RequestServices = Services(repo) }; http.Request.Path = path; http.Request.Method = method;
    if (user != null) http.Items[AuthorizeAttribute.UserItemKey] = user;
    var context = new AuthorizationFilterContext(new ActionContext(http, new RouteData(), new ActionDescriptor()), new List<IFilterMetadata>());
    await new AuthorizeAttribute().OnAuthorizationAsync(context); return context;
}
int? Status(AuthorizationFilterContext context) => (context.Result as ObjectResult)?.StatusCode;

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
    Require(PlanDefinition.Catalog.All(p => !string.IsNullOrWhiteSpace(p.Description) && p.FeatureAvailability.Length == 9));
    Require(PlanDefinition.Find("BASIC")!.FeatureAvailability.Count(feature => feature.Included) == 3);
    Require(PlanDefinition.Find("PROFESSIONAL")!.FeatureAvailability.Count(feature => feature.Included) == 6);
    Require(PlanDefinition.Find("ENTERPRISE")!.FeatureAvailability.All(feature => feature.Included));
    var resource = CommercialResourceAssembler.ToResource(PlanDefinition.Find("BASIC")!);
    Require(resource.Description.Length > 20 && resource.FeatureAvailability.Any(feature => !feature.Included));
});
await CheckAsync("invalid plan does not create checkout or purchase", async () => {
    var repo = new MemoryPurchases(); var checkout = new TestCheckout();
    var result = await new PlanPurchaseCommandService(repo, checkout, new MemoryUsers()).Handle(new StartPlanPurchaseCommand("buyer@example.test", "UNKNOWN", null), default);
    Require(result.IsFailure && checkout.Created == 0 && repo.Items.Count == 0);
});
await CheckAsync("active mill cannot start another initial purchase", async () => {
    var repo = new MemoryPurchases(); var existing = Purchase(7); existing.AttachCheckout("existing", "https://example.test"); existing.ConfirmPayment("existing", "subscription", DateTime.UtcNow.AddDays(10)); repo.Items.Add(existing);
    var checkout = new TestCheckout();
    var result = await new PlanPurchaseCommandService(repo, checkout, new MemoryUsers()).Handle(new StartPlanPurchaseCommand("buyer@example.test", "BASIC", 7), default);
    Require(result.IsFailure && result.Error.Code == "ACTIVE_SUBSCRIPTION" && checkout.Created == 0);
});
await CheckAsync("existing account cannot use public new customer purchase", async () => {
    var users = new MemoryUsers(); await users.AddAsync(User.RegisterAdministrator(new EmailAddress("buyer@example.test"), "hash"));
    var checkout = new TestCheckout();
    var result = await new PlanPurchaseCommandService(new MemoryPurchases(), checkout, users).Handle(new StartPlanPurchaseCommand("buyer@example.test", "BASIC", null), default);
    Require(result.IsFailure && result.Error.Code == "EXISTING_ACCOUNT" && checkout.Created == 0);
});
await CheckAsync("purchase returns private recovery secret while persisting its hash", async () => {
    var repo = new MemoryPurchases(); var checkout = new TestCheckout();
    var result = await new PlanPurchaseCommandService(repo, checkout, new MemoryUsers()).Handle(new StartPlanPurchaseCommand("buyer@example.test", "BASIC", null), default);
    Require(result.IsSuccess && checkout.Created == 1 && repo.Items.Count == 1);
    Require(repo.Items[0].Owns(result.Value!.RecoveryToken) && repo.Items[0].TokenHash != result.Value!.RecoveryToken && repo.Items[0].State == PurchaseState.PendingPayment);
});
await CheckAsync("confirmed checkout retry does not repeat payment transition", async () => {
    var repo = new MemoryPurchases(); var purchase = Purchase(); purchase.AttachCheckout("checkout-test", "https://example.test"); repo.Items.Add(purchase);
    var checkout = new TestCheckout(); var service = new PlanPurchaseCommandService(repo, checkout, new MemoryUsers());
    Require((await service.Handle(new ConfirmPlanPaymentCommand("checkout-test", "subscription-test"), default)).IsSuccess);
    Require((await service.Handle(new ConfirmPlanPaymentCommand("checkout-test", "subscription-test"), default)).IsSuccess);
    Require(checkout.EndRequests == 1 && purchase.State == PurchaseState.Paid);
});
await CheckAsync("unknown checkout cannot confirm a payment", async () => {
    var result = await new PlanPurchaseCommandService(new MemoryPurchases(), new TestCheckout(), new MemoryUsers()).Handle(new ConfirmPlanPaymentCommand("missing", "subscription"), default);
    Require(result.IsFailure && result.Error.Code == "PURCHASE_NOT_FOUND");
});
await CheckAsync("paid facade rejects pending invalid expired and claimed recovery", async () => {
    var repo = new MemoryPurchases(); var purchase = Purchase(); repo.Items.Add(purchase); var facade = new PaidPurchaseFacade(repo);
    Require(await facade.GetPurchaserEmail(purchase.Id, "synthetic-private-recovery-token", default) == null);
    purchase.AttachCheckout("checkout", "https://example.test"); purchase.ConfirmPayment("checkout", "subscription", DateTime.UtcNow.AddDays(10));
    Require(await facade.GetPurchaserEmail(purchase.Id, "wrong", default) == null);
    Require(await facade.GetPurchaserEmail(purchase.Id, "synthetic-private-recovery-token", default) == "buyer@example.test");
    await facade.Claim(purchase.Id, "synthetic-private-recovery-token", 7, default);
    Require(await facade.GetPurchaserEmail(purchase.Id, "synthetic-private-recovery-token", default) == null);
    var expired = Purchase(); expired.AttachCheckout("old", "https://example.test"); expired.ConfirmPayment("old", "old-subscription", DateTime.UtcNow.AddDays(-1)); repo.Items.Add(expired);
    Require(await facade.GetPurchaserEmail(expired.Id, "synthetic-private-recovery-token", default) == null);
});
await CheckAsync("subscription grants plan features only for an active matching mill", async () => {
    var repo = new MemoryPurchases(); var facade = new SubscriptionAccessFacade(repo);
    Require((await facade.GetAccess(7, default)).Features.Length == 0);
    foreach (var (plan, count) in new[] { ("BASIC", 1), ("PROFESSIONAL", 3), ("ENTERPRISE", 5) }) {
        var purchase = new PlanPurchase("buyer@example.test", plan, "secret", 7); purchase.AttachCheckout(plan, "https://example.test"); purchase.ConfirmPayment(plan, "subscription", DateTime.UtcNow.AddDays(10)); repo.Items.Clear(); repo.Items.Add(purchase);
        Require((await facade.GetAccess(7, default)).Features.Length == count);
        Require((await facade.GetAccess(8, default)).Features.Length == 0);
        purchase.Suspend(); Require((await facade.GetAccess(7, default)).Features.Length == 0);
    }
});
await CheckAsync("paid registration uses verified purchase email hashes password and claims one mill", async () => {
    var repo = new MemoryPurchases(); var purchase = Purchase(); purchase.AttachCheckout("checkout", "https://example.test"); purchase.ConfirmPayment("checkout", "subscription", DateTime.UtcNow.AddDays(10)); repo.Items.Add(purchase);
    var users = new MemoryUsers(); var mills = new MemoryMills();
    var currentMill = new CurrentMillContext();
    var service = new PaidAdministratorCommandService(new PaidPurchaseService(new PaidPurchaseFacade(repo)), users, mills, new TestHashing(), currentMill);
    var command = new RegisterPaidAdministratorCommand(purchase.Id, "synthetic-private-recovery-token", "Example-pass-123", "Owner", "Mill", "Lambayeque");
    var result = await service.Handle(command, default);
    Require(result.IsSuccess && users.Users.Count == 1 && mills.Items.Count == 1);
    var user = users.Users.Single(); Require(user.Email.Address == purchase.Email && user.Role == User.AdministratorRole && user.PasswordHash == "test-hash");
    Require(user.MillId == mills.Items[0].Id && purchase.MillId == user.MillId && purchase.State == PurchaseState.Active);
    Require(currentMill.MillId == user.MillId);
    Require((await service.Handle(command, default)).IsFailure && users.Users.Count == 1 && mills.Items.Count == 1);
});
await CheckAsync("pending wrong token and expired payment cannot create accounts or mills", async () => {
    foreach (var scenario in new[] { "pending", "wrong-token", "expired" }) {
        var repo = new MemoryPurchases(); var purchase = Purchase(); repo.Items.Add(purchase);
        if (scenario != "pending") { purchase.AttachCheckout("checkout", "https://example.test"); purchase.ConfirmPayment("checkout", "subscription", DateTime.UtcNow.AddDays(scenario == "expired" ? -1 : 10)); }
        var users = new MemoryUsers(); var mills = new MemoryMills();
        var result = await new PaidAdministratorCommandService(new PaidPurchaseService(new PaidPurchaseFacade(repo)), users, mills, new TestHashing(), new CurrentMillContext()).Handle(new RegisterPaidAdministratorCommand(purchase.Id, scenario == "wrong-token" ? "wrong" : "synthetic-private-recovery-token", "Example-pass-123", "Owner", "Mill", "Lambayeque"), default);
        Require(result.IsFailure && result.Error.Code == "PURCHASE_NOT_PAID" && users.Users.Count == 0 && mills.Items.Count == 0);
    }
});
await CheckAsync("duplicate administrator email cannot consume paid purchase or add a mill", async () => {
    var repo = new MemoryPurchases(); var purchase = Purchase(); purchase.AttachCheckout("checkout", "https://example.test"); purchase.ConfirmPayment("checkout", "subscription", DateTime.UtcNow.AddDays(10)); repo.Items.Add(purchase);
    var users = new MemoryUsers(); await users.AddAsync(User.RegisterAdministrator(new EmailAddress(purchase.Email), "existing-hash")); var mills = new MemoryMills();
    var result = await new PaidAdministratorCommandService(new PaidPurchaseService(new PaidPurchaseFacade(repo)), users, mills, new TestHashing(), new CurrentMillContext()).Handle(new RegisterPaidAdministratorCommand(purchase.Id, "synthetic-private-recovery-token", "Example-pass-123", "Owner", "Mill", "Lambayeque"), default);
    Require(result.IsFailure && result.Error.Code == "DUPLICATE_EMAIL" && users.Users.Count == 1 && mills.Items.Count == 0 && purchase.State == PurchaseState.Paid);
});
await CheckAsync("purchase recovery endpoint hides purchase details without the private token", async () => {
    var repo = new MemoryPurchases(); var purchase = Purchase(); repo.Items.Add(purchase); var provider = Services(repo);
    var controller = new PurchasesController(null!, new PlanPurchaseQueryService(repo), provider.GetRequiredService<Factory>()) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { RequestServices = provider } } };
    Require(await controller.Status(purchase.Id, "wrong", default) is NotFoundResult);
    Require(await controller.Status(Guid.NewGuid(), "synthetic-private-recovery-token", default) is NotFoundResult);
    var result = await controller.Status(purchase.Id, "synthetic-private-recovery-token", default) as OkObjectResult;
    Require(result != null); var json = System.Text.Json.JsonSerializer.Serialize(result!.Value);
    Require(json.Contains("PENDING_PAYMENT") && !json.Contains(purchase.TokenHash) && !json.Contains("synthetic-private-recovery-token"));
});
Check("member response excludes password hash and session version", () => {
    var json = System.Text.Json.JsonSerializer.Serialize(MemberAssembler.ToResource(Role("ADMINISTRATOR")));
    Require(!json.Contains("PasswordHash") && !json.Contains("TokenVersion") && json.Contains("Permissions") && json.Contains("MillId"));
});
await CheckAsync("authorization rejects anonymous requests and sets bearer challenge", async () => {
    var result = await Authorize("/api/v1/production-batches", "GET", null, ActivePlan());
    Require(Status(result) == 401 && result.HttpContext.Response.Headers.WWWAuthenticate == "Bearer");
});
await CheckAsync("reports require both administrator role and a plan including reports", async () => {
    Require(Status(await Authorize("/api/v1/reports/summary", "GET", Role("PRODUCTION_OPERATOR"), ActivePlan())) == 403);
    Require(Status(await Authorize("/api/v1/reports/summary", "GET", Role("ADMINISTRATOR"), ActivePlan("BASIC"))) == 403);
    Require((await Authorize("/api/v1/reports/summary", "GET", Role("ADMINISTRATOR"), ActivePlan())).Result == null);
});
await CheckAsync("production and asset writes respect distinct member roles", async () => {
    Require((await Authorize("/api/v1/production-batches", "POST", Role("PRODUCTION_OPERATOR"), ActivePlan("BASIC"))).Result == null);
    Require(Status(await Authorize("/api/v1/production-batches", "POST", Role("MAINTENANCE_TECHNICIAN"), ActivePlan())) == 403);
    Require((await Authorize("/api/v1/machines", "POST", Role("MAINTENANCE_TECHNICIAN"), ActivePlan())).Result == null);
    Require(Status(await Authorize("/api/v1/machines", "POST", Role("PRODUCTION_OPERATOR"), ActivePlan())) == 403);
});
await CheckAsync("operator cannot write operational readings and inactive plan cannot access production", async () => {
    Require(Status(await Authorize("/api/v1/operational-readings", "POST", Role("PRODUCTION_OPERATOR"), ActivePlan())) == 403);
    Require(Status(await Authorize("/api/v1/production-batches", "GET", Role("ADMINISTRATOR"), new MemoryPurchases())) == 403);
});
await CheckAsync("subscription endpoint reads only authenticated member mill", async () => {
    var repo = ActivePlan(); var user = Role("ADMINISTRATOR");
    var controller = new SubscriptionController(new SubscriptionAccessFacade(repo)) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
    controller.HttpContext.Items["User"] = user;
    Require((await controller.Get(default) as OkObjectResult)?.Value is SubscriptionResource { State: "ACTIVE" });
    controller.HttpContext.Items["User"] = User.Register(new EmailAddress("other@example.test"), "hash", "Other", "ADMINISTRATOR", 8);
    Require((await controller.Get(default) as OkObjectResult)?.Value is SubscriptionResource { State: "INACTIVE" });
});
await CheckAsync("membership endpoints hide other mills and reject non administrator management", async () => {
    var users = new MemoryUsers(); var current = Role("ADMINISTRATOR"); await users.AddAsync(current);
    await users.AddAsync(User.Register(new EmailAddress("other@example.test"), "hash", "Other", "ADMINISTRATOR", 8));
    var provider = Services(new MemoryPurchases());
    var controller = new MembershipController(null!, new UserQueryService(users), provider.GetRequiredService<Factory>()) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { RequestServices = provider } } };
    controller.HttpContext.Items["User"] = current;
    var members = (await controller.List(default) as OkObjectResult)?.Value as IEnumerable<MemberResource>;
    Require(members != null && members.Count() == 1 && members.Single().MillId == 7);
    Require(await controller.Update(2, new UpdateProfileResource("Changed"), default) is NotFoundResult);
    Require(await controller.Assign(2, new AssignRoleResource("PRODUCTION_OPERATOR"), default) is NotFoundResult);
    controller.HttpContext.Items["User"] = Role("PRODUCTION_OPERATOR");
    Require((await controller.List(default) as ObjectResult)?.StatusCode == 403);
});
Check("paid registration request validates password and required identity fields", () => {
    var issues = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
    var resource = new PaidRegistrationResource(Guid.NewGuid(), "short", "", "", "");
    // MVC validates positional records using constructor parameter metadata.
    var parameters = typeof(PaidRegistrationResource).GetConstructors().Single().GetParameters();
    foreach (var name in new[] { "Password", "FullName", "MillName", "MillLocation" }) {
        var attributes = parameters.Single(p => p.Name == name).GetCustomAttributes(typeof(System.ComponentModel.DataAnnotations.ValidationAttribute), true).Cast<System.ComponentModel.DataAnnotations.ValidationAttribute>();
        var value = typeof(PaidRegistrationResource).GetProperty(name)!.GetValue(resource);
        Require(!System.ComponentModel.DataAnnotations.Validator.TryValidateValue(value, new System.ComponentModel.DataAnnotations.ValidationContext(resource), issues, attributes));
    }
});
Console.WriteLine($"RESULT {passed} passed; 0 failed. In-memory checks and direct controller/filter calls with simulated checkout and payment fixtures; no database, HTTP server, Stripe or payment performed.");

sealed class MemoryMills : IRiceMillRepository {
    public List<RiceMill> Items { get; } = [];
    public Task Add(RiceMill mill, CancellationToken t) { Items.Add(mill); return Task.CompletedTask; }
    public Task<RiceMill?> Find(long id, CancellationToken t) => Task.FromResult(Items.FirstOrDefault(m => m.Id == id));
}
sealed class TestHashing : IHashingService {
    public string HashPassword(string password) => "test-hash";
    public bool VerifyPassword(string password, string hash) => hash == "test-hash";
}

sealed class MemoryPurchases : IPlanPurchaseRepository {
    public List<PlanPurchase> Items { get; } = [];
    public Task<PlanPurchase?> Find(Guid id, CancellationToken t) => Task.FromResult(Items.FirstOrDefault(p => p.Id == id));
    public Task<PlanPurchase?> ByCheckout(string id, CancellationToken t) => Task.FromResult(Items.FirstOrDefault(p => p.CheckoutId == id));
    public Task<PlanPurchase?> BySubscription(string id, CancellationToken t) => Task.FromResult(Items.FirstOrDefault(p => p.SubscriptionId == id));
    public Task<PlanPurchase?> Active(long mill, CancellationToken t) => Task.FromResult(Items.FirstOrDefault(p => p.MillId == mill && p.State == PurchaseState.Active && p.ActiveUntil > DateTime.UtcNow));
    public Task Add(PlanPurchase purchase, CancellationToken t) { Items.Add(purchase); return Task.CompletedTask; }
}
sealed class TestCheckout : ISubscriptionCheckout {
    public int Created { get; private set; }
    public int EndRequests { get; private set; }
    public Task<CheckoutResult> Create(Guid id, string email, string plan, CancellationToken t) { Created++; return Task.FromResult(new CheckoutResult("checkout-test", "https://example.test/checkout")); }
    public Task<DateTime> SubscriptionEnd(string id, CancellationToken t) { EndRequests++; return Task.FromResult(DateTime.UtcNow.AddDays(30)); }
    public bool Verify(string body, string signature) => false;
}
sealed class MemoryUsers : IUserRepository, IAccountLookup {
    public List<User> Users { get; } = [];
    public Task AddAsync(User user, CancellationToken token = default) { typeof(User).GetProperty(nameof(User.Id))!.SetValue(user, new UserId(Users.Count + 1)); Users.Add(user); return Task.CompletedTask; }
    public Task<User?> FindByIdAsync(long id, CancellationToken token = default) => Task.FromResult(Users.FirstOrDefault(u => u.Id.Value == id));
    public Task<User?> FindByIdAsNoTrackingAsync(long id, CancellationToken token = default) => FindByIdAsync(id, token);
    public Task<bool> ExistsByIdAsync(long id, CancellationToken token = default) => Task.FromResult(Users.Any(u => u.Id.Value == id));
    public Task<User?> FindByEmailAsync(EmailAddress email, CancellationToken token = default) => Task.FromResult(Users.FirstOrDefault(u => u.Email == email));
    public async Task<bool> Exists(string email, CancellationToken token) =>
        await FindByEmailAsync(new EmailAddress(email), token) is not null;
    public Task<bool> AnyAsync(CancellationToken token = default) => Task.FromResult(Users.Count > 0);
    public Task<IReadOnlyList<User>> ListAsync(CancellationToken token = default) => Task.FromResult<IReadOnlyList<User>>(Users.ToArray());
}
'@
[IO.File]::WriteAllText((Join-Path $WorkDirectory 'Program.cs'), $checks)
Write-Host "Preserved test workspace: $WorkDirectory"
& dotnet run --project (Join-Path $WorkDirectory 'PurchaseChecks.csproj') --nologo
if ($LASTEXITCODE -ne 0) { throw "Purchase regression checks failed (exit $LASTEXITCODE)." }
