using Molinex.Platform.CommercialEngagement.Domain.Model.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Molinex.Platform.Shared.Infrastructure.Persistence.EntityFrameworkCore.Configuration;
using Molinex.Platform.CommercialEngagement.Domain.Model.Aggregates;
using Molinex.Platform.CommercialEngagement.Domain.Repositories;
namespace Molinex.Platform.CommercialEngagement.Infrastructure.Persistence.EntityFrameworkCore.Repositories;
public class PlanPurchaseRepository(AppDbContext db):IPlanPurchaseRepository {
 public Task<PlanPurchase?> Find(Guid id,CancellationToken t)=>db.Set<PlanPurchase>().FirstOrDefaultAsync(p=>p.Id==id,t);
 public Task<PlanPurchase?> ByCheckout(string id,CancellationToken t)=>db.Set<PlanPurchase>().FirstOrDefaultAsync(p=>p.CheckoutId==id,t);
 public Task<PlanPurchase?> Active(long millId,CancellationToken t)=>db.Set<PlanPurchase>().FirstOrDefaultAsync(p=>p.MillId==millId&&p.State==PurchaseState.Active&&p.ActiveUntil>DateTime.UtcNow,t);
 public Task<PlanPurchase?> BySubscription(string id,CancellationToken t)=>db.Set<PlanPurchase>().FirstOrDefaultAsync(p=>p.SubscriptionId==id,t);
 public async Task Add(PlanPurchase p,CancellationToken t)=>await db.AddAsync(p,t);
}
