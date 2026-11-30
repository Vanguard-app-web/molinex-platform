namespace Molinex.Platform.CommercialEngagement.Domain.Model.ValueObjects;
public enum PurchaseState {PendingPayment,Paid,Active,Suspended}
public static class PurchaseStateCodes {
 public static string ToCode(this PurchaseState s)=>s switch{PurchaseState.PendingPayment=>"PENDING_PAYMENT",PurchaseState.Paid=>"PAID",PurchaseState.Active=>"ACTIVE",_=>"SUSPENDED"};
 public static PurchaseState FromCode(string s)=>s switch{"PENDING_PAYMENT"=>PurchaseState.PendingPayment,"PAID"=>PurchaseState.Paid,"ACTIVE"=>PurchaseState.Active,"SUSPENDED"=>PurchaseState.Suspended,_=>throw new InvalidOperationException("Unknown purchase state.")};
}
