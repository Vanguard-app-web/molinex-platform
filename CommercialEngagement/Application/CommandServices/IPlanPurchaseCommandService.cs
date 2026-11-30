using Molinex.Platform.CommercialEngagement.Domain.Model.Commands;
namespace Molinex.Platform.CommercialEngagement.Application.CommandServices;
public interface IPlanPurchaseCommandService {
 Task<Result<StartedPurchase>> Handle(StartPlanPurchaseCommand c,CancellationToken t);
 Task<Result<bool>> Handle(ConfirmPlanPaymentCommand c,CancellationToken t);
 Task<Result<bool>> Handle(FailPlanPaymentCommand c,CancellationToken t);
 Task<Result<bool>> Handle(ReconcileSubscriptionCommand c,CancellationToken t);
}
