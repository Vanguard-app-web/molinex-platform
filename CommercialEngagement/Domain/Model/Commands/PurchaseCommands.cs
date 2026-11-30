using Cortex.Mediator.Commands;
namespace Molinex.Platform.CommercialEngagement.Domain.Model.Commands;
public record StartPlanPurchaseCommand(string Email,string Plan,long? MillId):ICommand<Result<StartedPurchase>>;
public record StartedPurchase(Guid Id,string RecoveryToken,string CheckoutUrl);
public record ConfirmPlanPaymentCommand(string CheckoutId, string SubscriptionId, DateTime? OccurredAt = null)
    : ICommand<Result<bool>>;

public enum CheckoutFailureReason { PaymentFailed, Expired }

public record FailPlanPaymentCommand(string CheckoutId, CheckoutFailureReason Reason, DateTime OccurredAt)
    : ICommand<Result<bool>>;

public record ReconcileSubscriptionCommand(
    string SubscriptionId, string? StatusHint, DateTime OccurredAt) : ICommand<Result<bool>>;
