using Molinex.Platform.CommercialEngagement.Domain.Model.Aggregates;

namespace Molinex.Platform.CommercialEngagement.Application.QueryServices;

public interface IPlanPurchaseQueryService
{
    Task<PlanPurchase?> FindRecoverable(Guid id, string recoveryToken, CancellationToken cancellationToken);
}
