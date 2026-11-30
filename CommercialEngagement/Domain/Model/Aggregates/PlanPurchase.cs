using Molinex.Platform.CommercialEngagement.Domain.Model.ValueObjects;
using Molinex.Platform.CommercialEngagement.Domain.Model.Events;
using System.Security.Cryptography;
using System.Text;
namespace Molinex.Platform.CommercialEngagement.Domain.Model.Aggregates;
public class PlanPurchase:AuditableAggregateRoot {
 public Guid Id {get;private set;}=Guid.NewGuid();
 public string Email {get;private set;}=""; public string PlanCode {get;private set;}="";
 public string TokenHash {get;private set;}=""; public PurchaseState State {get;private set;}=PurchaseState.PendingPayment;
 public string? CheckoutUrl {get;private set;}
 public string? CheckoutId {get;private set;} public string? SubscriptionId {get;private set;}
 public long? MillId {get;private set;} public DateTime? ActiveUntil {get;private set;}
 private PlanPurchase(){}
 public PlanPurchase(string email,string plan,string token,long? millId){Email=email.Trim().ToLowerInvariant();PlanCode=plan;TokenHash=PurchaseRecoveryToken.FromSecret(token).Hash;MillId=millId;}
 public bool Owns(string token)=>new PurchaseRecoveryToken(TokenHash).Matches(token);
 public void AttachCheckout(string id,string url){if(State!=PurchaseState.PendingPayment)throw new InvalidOperationException();CheckoutId=id;CheckoutUrl=url;}
 public void ConfirmPayment(string checkout,string subscription,DateTime until){if(CheckoutId!=checkout)throw new InvalidOperationException();SubscriptionId=subscription;ActiveUntil=until;State=MillId.HasValue?PurchaseState.Active:PurchaseState.Paid;AddDomainEvent(()=>new PlanPurchasePaid(Id,PlanCode));}
 public void Claim(long mill){if(State!=PurchaseState.Paid||MillId.HasValue)throw new InvalidOperationException();MillId=mill;State=PurchaseState.Active;AddDomainEvent(()=>new PlanPurchaseRegistered(Id,mill));}
 public void Suspend()=>State=PurchaseState.Suspended;
}
