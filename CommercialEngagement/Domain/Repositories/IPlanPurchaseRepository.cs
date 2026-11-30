using Molinex.Platform.CommercialEngagement.Domain.Model.Aggregates;
namespace Molinex.Platform.CommercialEngagement.Domain.Repositories;
public interface IPlanPurchaseRepository {
 Task<PlanPurchase?> Find(Guid id,CancellationToken t);
 Task<PlanPurchase?> ByCheckout(string id,CancellationToken t);
 Task<PlanPurchase?> Active(long millId,CancellationToken t);
 Task<PlanPurchase?> BySubscription(string id,CancellationToken t);
 Task Add(PlanPurchase purchase,CancellationToken t);
}
