namespace Molinex.Platform.CommercialEngagement.Application.Internal.OutboundServices;

public sealed record CheckoutResult(string Id, string Url);
public sealed record SubscriptionSnapshot(string Id, string Status, DateTime? CurrentPeriodEnd);

public interface ISubscriptionCheckout
{
    Task<CheckoutResult> Create(Guid purchaseId, string email, string plan,
        CancellationToken cancellationToken);

    Task<DateTime> SubscriptionEnd(string subscriptionId, CancellationToken cancellationToken);

    async Task<SubscriptionSnapshot> SubscriptionStatus(string subscriptionId,
        CancellationToken cancellationToken) =>
        new(subscriptionId, "active", await SubscriptionEnd(subscriptionId, cancellationToken));

    bool Verify(string body, string signature);
}
