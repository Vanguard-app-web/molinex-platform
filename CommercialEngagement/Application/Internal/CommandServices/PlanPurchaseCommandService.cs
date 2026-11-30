using Cortex.Mediator.Commands;
using System.Security.Cryptography;
using Molinex.Platform.CommercialEngagement.Domain.Repositories;
using Molinex.Platform.CommercialEngagement.Domain.Model.Commands;
using Molinex.Platform.CommercialEngagement.Domain.Model.ValueObjects;
using Molinex.Platform.CommercialEngagement.Domain.Model.Aggregates;
using Molinex.Platform.CommercialEngagement.Application.CommandServices;
using Molinex.Platform.CommercialEngagement.Application.Internal.OutboundServices;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Repositories;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.ValueObjects;
namespace Molinex.Platform.CommercialEngagement.Application.Internal.CommandServices;
public class PlanPurchaseCommandService(IPlanPurchaseRepository purchases,ISubscriptionCheckout checkout,IUserRepository users):IPlanPurchaseCommandService,ICommandHandler<StartPlanPurchaseCommand,Result<StartedPurchase>>,ICommandHandler<ConfirmPlanPaymentCommand,Result<bool>>,ICommandHandler<UpdateSubscriptionBillingCommand,Result<bool>> {
 public async Task<Result<StartedPurchase>> Handle(StartPlanPurchaseCommand c,CancellationToken t){
  if(PlanDefinition.Find(c.Plan)==null || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(c.Email))return Result<StartedPurchase>.Failure(Error.Validation("INVALID_PLAN","Choose a valid plan and email."));
  if(c.MillId.HasValue && await purchases.Active(c.MillId.Value,t)!=null)return Result<StartedPurchase>.Failure(Error.Conflict("ACTIVE_SUBSCRIPTION","This mill already has an active plan."));
  if(!c.MillId.HasValue && await users.FindByEmailAsync(new EmailAddress(c.Email),t)!=null)return Result<StartedPurchase>.Failure(Error.Conflict("EXISTING_ACCOUNT","Sign in to buy a plan for your existing mill."));
  var token=Convert.ToHexString(RandomNumberGenerator.GetBytes(32));var purchase=new PlanPurchase(c.Email,c.Plan,token,c.MillId);
  var session=await checkout.Create(purchase.Id,purchase.Email,purchase.PlanCode,t);purchase.AttachCheckout(session.Id,session.Url);await purchases.Add(purchase,t);return Result<StartedPurchase>.Success(new(purchase.Id,token,session.Url));
 }
 public async Task<Result<bool>> Handle(UpdateSubscriptionBillingCommand c,CancellationToken t){var p=await purchases.BySubscription(c.SubscriptionId,t);if(p==null)return Result<bool>.Success(true);if(c.Paid){var end=await checkout.SubscriptionEnd(c.SubscriptionId,t);p.ConfirmPayment(p.CheckoutId!,c.SubscriptionId,end);}else p.Suspend();return Result<bool>.Success(true);}
 public async Task<Result<bool>> Handle(ConfirmPlanPaymentCommand c,CancellationToken t){var p=await purchases.ByCheckout(c.CheckoutId,t);if(p==null)return Result<bool>.Failure(Error.NotFound("PURCHASE_NOT_FOUND","Purchase not found."));if(p.State!=PurchaseState.PendingPayment)return Result<bool>.Success(true);var end=await checkout.SubscriptionEnd(c.SubscriptionId,t);p.ConfirmPayment(c.CheckoutId,c.SubscriptionId,end);return Result<bool>.Success(true);}
}
