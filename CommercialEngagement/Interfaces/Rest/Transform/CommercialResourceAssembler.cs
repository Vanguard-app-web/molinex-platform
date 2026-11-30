using Molinex.Platform.CommercialEngagement.Domain.Model.Aggregates;
using Molinex.Platform.CommercialEngagement.Domain.Model.Commands;
using Molinex.Platform.CommercialEngagement.Domain.Model.ValueObjects;
using Molinex.Platform.CommercialEngagement.Interfaces.Acl;
using Molinex.Platform.CommercialEngagement.Interfaces.Rest.Resources;

namespace Molinex.Platform.CommercialEngagement.Interfaces.Rest.Transform;

public static class CommercialResourceAssembler
{
    public static PlanResource ToResource(PlanDefinition plan) =>
        new(plan.Id, plan.Name, plan.Description, plan.PriceLabel, plan.Amount, plan.Currency, "MONTHLY",
            plan.Features,
            plan.FeatureAvailability.Select(feature =>
                new PlanFeatureResource(feature.Code, feature.Label, feature.Included)).ToArray());

    public static StartedPurchaseResource ToResource(StartedPurchase purchase) =>
        new(purchase.Id, purchase.RecoveryToken, purchase.CheckoutUrl);

    public static PurchaseStatusResource ToResource(PlanPurchase purchase) =>
        new(purchase.Id, purchase.Email, purchase.PlanCode, purchase.State.ToCode(), purchase.ActiveUntil,
            purchase.CheckoutUrl);

    public static SubscriptionResource ToResource(SubscriptionAccess subscription) =>
        new(subscription.State, subscription.PlanCode, subscription.ActiveUntil, subscription.Features);
}
