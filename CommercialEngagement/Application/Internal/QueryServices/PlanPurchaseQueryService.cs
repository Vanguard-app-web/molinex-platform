using Molinex.Platform.CommercialEngagement.Application.QueryServices;
using Molinex.Platform.CommercialEngagement.Domain.Model.Aggregates;
using Molinex.Platform.CommercialEngagement.Domain.Repositories;

namespace Molinex.Platform.CommercialEngagement.Application.Internal.QueryServices;

public sealed class PlanPurchaseQueryService(IPlanPurchaseRepository purchases) : IPlanPurchaseQueryService
{
    public async Task<PlanPurchase?> FindRecoverable(Guid id, string recoveryToken,
        CancellationToken cancellationToken)
    {
        var purchase = await purchases.Find(id, cancellationToken);
        return purchase is not null && purchase.Owns(recoveryToken) ? purchase : null;
    }
}
