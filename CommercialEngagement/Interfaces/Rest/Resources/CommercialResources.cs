using System.ComponentModel.DataAnnotations;

namespace Molinex.Platform.CommercialEngagement.Interfaces.Rest.Resources;

public sealed record PlanResource(
    string Id, string Name, string Description, string PriceLabel, decimal Amount, string Currency,
    string BillingPeriod, string[] Features, PlanFeatureResource[] FeatureAvailability);

public sealed record PlanFeatureResource(string Code, string Label, bool Included);

public sealed record ValuePropositionResource(string Headline, string[] Benefits);

public sealed record StartPurchaseResource(
    [Required, EmailAddress] string Email,
    [Required] string Plan);

public sealed record StartedPurchaseResource(Guid Id, string RecoveryToken, string CheckoutUrl);

public sealed record PurchaseStatusResource(
    Guid Id, string Email, string PlanCode, string State, DateTime? ActiveUntil, string? CheckoutUrl);

public sealed record SubscriptionResource(
    string State, string? PlanCode, DateTime? ActiveUntil, string[] Features);
