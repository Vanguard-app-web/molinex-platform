using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using Cortex.Mediator.Commands;
using Molinex.Platform.CommercialEngagement.Application.CommandServices;
using Molinex.Platform.CommercialEngagement.Application.Internal.OutboundServices;
using Molinex.Platform.CommercialEngagement.Application.OutboundServices;
using Molinex.Platform.CommercialEngagement.Domain.Model.Aggregates;
using Molinex.Platform.CommercialEngagement.Domain.Model.Commands;
using Molinex.Platform.CommercialEngagement.Domain.Model.ValueObjects;
using Molinex.Platform.CommercialEngagement.Domain.Repositories;
using Molinex.Platform.Shared.Application.Context;

namespace Molinex.Platform.CommercialEngagement.Application.Internal.CommandServices;

public class PlanPurchaseCommandService(
    IPlanPurchaseRepository purchases,
    ISubscriptionCheckout checkout,
    IAccountLookup accounts,
    ICurrentMillContextAccessor? currentMill = null) :
    IPlanPurchaseCommandService,
    ICommandHandler<StartPlanPurchaseCommand, Result<StartedPurchase>>,
    ICommandHandler<ConfirmPlanPaymentCommand, Result<bool>>,
    ICommandHandler<FailPlanPaymentCommand, Result<bool>>,
    ICommandHandler<ReconcileSubscriptionCommand, Result<bool>>
{
    public async Task<Result<StartedPurchase>> Handle(StartPlanPurchaseCommand command,
        CancellationToken cancellationToken)
    {
        if (PlanDefinition.Find(command.Plan) is null ||
            !new EmailAddressAttribute().IsValid(command.Email))
            return Result<StartedPurchase>.Failure(
                Error.Validation("INVALID_PLAN", "Choose a valid plan and email."));
        if (command.MillId.HasValue &&
            await purchases.Active(command.MillId.Value, cancellationToken) is not null)
            return Result<StartedPurchase>.Failure(
                Error.Conflict("ACTIVE_SUBSCRIPTION", "This mill already has an active plan."));
        if (!command.MillId.HasValue && await accounts.Exists(command.Email, cancellationToken))
            return Result<StartedPurchase>.Failure(
                Error.Conflict("EXISTING_ACCOUNT", "Sign in to buy a plan for your existing mill."));

        var recoveryToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var purchase = new PlanPurchase(command.Email, command.Plan, recoveryToken, command.MillId);
        var session = await checkout.Create(purchase.Id, purchase.Email, purchase.PlanCode, cancellationToken);
        purchase.AttachCheckout(session.Id, session.Url);
        await purchases.Add(purchase, cancellationToken);
        return Result<StartedPurchase>.Success(new StartedPurchase(purchase.Id, recoveryToken, session.Url));
    }

    public async Task<Result<bool>> Handle(ConfirmPlanPaymentCommand command,
        CancellationToken cancellationToken)
    {
        var purchase = await purchases.ByCheckout(command.CheckoutId, cancellationToken);
        if (purchase is null)
            return Result<bool>.Failure(Error.NotFound("PURCHASE_NOT_FOUND", "Purchase not found."));
        UsePurchaseMill(purchase);
        if (purchase.State is PurchaseState.Paid or PurchaseState.Active) return Result<bool>.Success(true);

        var end = await checkout.SubscriptionEnd(command.SubscriptionId, cancellationToken);
        purchase.ConfirmPayment(command.CheckoutId, command.SubscriptionId, end, command.OccurredAt);
        return Result<bool>.Success(true);
    }

    public async Task<Result<bool>> Handle(FailPlanPaymentCommand command,
        CancellationToken cancellationToken)
    {
        var purchase = await purchases.ByCheckout(command.CheckoutId, cancellationToken);
        if (purchase is null) return Result<bool>.Success(true);
        UsePurchaseMill(purchase);
        purchase.FailCheckout(command.Reason == CheckoutFailureReason.Expired, command.OccurredAt);
        return Result<bool>.Success(true);
    }

    public async Task<Result<bool>> Handle(ReconcileSubscriptionCommand command,
        CancellationToken cancellationToken)
    {
        var purchase = await purchases.BySubscription(command.SubscriptionId, cancellationToken);
        if (purchase is null) return Result<bool>.Success(true);
        UsePurchaseMill(purchase);

        string status;
        DateTime? periodEnd;
        if (string.Equals(command.StatusHint, "canceled", StringComparison.OrdinalIgnoreCase))
        {
            status = "canceled";
            periodEnd = null;
        }
        else
        {
            var current = await checkout.SubscriptionStatus(command.SubscriptionId, cancellationToken);
            status = current.Status;
            periodEnd = current.CurrentPeriodEnd;
        }

        purchase.ReconcileSubscription(status, periodEnd, command.OccurredAt);
        return Result<bool>.Success(true);
    }

    private void UsePurchaseMill(PlanPurchase purchase)
    {
        if (!purchase.MillId.HasValue || currentMill is null) return;
        if (currentMill.MillId.HasValue && currentMill.MillId.Value != purchase.MillId.Value)
            throw new InvalidOperationException("The purchase belongs to another mill context.");
        currentMill.Set(purchase.MillId.Value);
    }
}
