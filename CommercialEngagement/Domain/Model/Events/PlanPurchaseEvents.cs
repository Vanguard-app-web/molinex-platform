namespace Molinex.Platform.CommercialEngagement.Domain.Model.Events;
public record PlanPurchasePaid(Guid PurchaseId,string PlanCode):IEvent;
public record PlanPurchaseRegistered(Guid PurchaseId,long MillId):IEvent;
