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
 public DateTime? LastPaymentEventAt {get;private set;}
 private PlanPurchase(){}
 public PlanPurchase(string email,string plan,string token,long? millId){Email=email.Trim().ToLowerInvariant();PlanCode=plan;TokenHash=PurchaseRecoveryToken.FromSecret(token).Hash;MillId=millId;}
 public bool Owns(string token)=>new PurchaseRecoveryToken(TokenHash).Matches(token);
 public void AttachCheckout(string id,string url){if(State!=PurchaseState.PendingPayment)throw new InvalidOperationException();CheckoutId=id;CheckoutUrl=url;}
 public bool ConfirmPayment(string checkout,string subscription,DateTime until,DateTime? occurredAt=null){if(CheckoutId!=checkout)throw new InvalidOperationException();if(IsStale(occurredAt))return false;var wasPaid=State is PurchaseState.Paid or PurchaseState.Active;SubscriptionId=subscription;ActiveUntil=until;State=MillId.HasValue?PurchaseState.Active:PurchaseState.Paid;Record(occurredAt);if(!wasPaid)AddDomainEvent(()=>new PlanPurchasePaid(Id,PlanCode));return true;}
 public bool FailCheckout(bool expired,DateTime occurredAt){if(IsStale(occurredAt)||State!=PurchaseState.PendingPayment)return false;State=expired?PurchaseState.Expired:PurchaseState.PaymentFailed;CheckoutUrl=null;Record(occurredAt);return true;}
 public bool ReconcileSubscription(string status,DateTime? until,DateTime occurredAt){if(IsStale(occurredAt))return false;var normalized=status.Trim().ToLowerInvariant();if(normalized is "active" or "trialing"){if(until.HasValue)ActiveUntil=until;State=MillId.HasValue?PurchaseState.Active:PurchaseState.Paid;}else if(normalized is "past_due" or "unpaid" or "canceled" or "incomplete" or "incomplete_expired" or "paused"){State=PurchaseState.Suspended;}else return false;Record(occurredAt);return true;}
 public void Claim(long mill){if(State!=PurchaseState.Paid||MillId.HasValue)throw new InvalidOperationException();MillId=mill;State=PurchaseState.Active;AddDomainEvent(()=>new PlanPurchaseRegistered(Id,mill));}
 public void Suspend()=>State=PurchaseState.Suspended;
 private bool IsStale(DateTime? occurredAt)=>occurredAt.HasValue&&LastPaymentEventAt.HasValue&&occurredAt.Value<=LastPaymentEventAt.Value;
 private void Record(DateTime? occurredAt){if(occurredAt.HasValue)LastPaymentEventAt=DateTime.SpecifyKind(occurredAt.Value,DateTimeKind.Utc);}
}
