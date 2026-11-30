using Cortex.Mediator.Commands;
namespace Molinex.Platform.CommercialEngagement.Domain.Model.Commands;
public record StartPlanPurchaseCommand(string Email,string Plan,long? MillId):ICommand<Result<StartedPurchase>>;
public record StartedPurchase(Guid Id,string RecoveryToken,string CheckoutUrl);
public record ConfirmPlanPaymentCommand(string CheckoutId,string SubscriptionId):ICommand<Result<bool>>;

public record UpdateSubscriptionBillingCommand(string SubscriptionId,bool Paid):ICommand<Result<bool>>;
