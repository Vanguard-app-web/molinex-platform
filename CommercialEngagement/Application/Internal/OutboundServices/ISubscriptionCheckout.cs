namespace Molinex.Platform.CommercialEngagement.Application.Internal.OutboundServices;

public sealed record CheckoutResult(string Id, string Url);

public interface ISubscriptionCheckout
{
    Task<CheckoutResult> Create(Guid purchaseId, string email, string plan,
        CancellationToken cancellationToken);

    Task<DateTime> SubscriptionEnd(string subscriptionId, CancellationToken cancellationToken);

    bool Verify(string body, string signature);
}
