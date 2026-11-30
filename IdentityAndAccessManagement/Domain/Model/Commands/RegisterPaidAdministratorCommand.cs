using Cortex.Mediator.Commands;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Aggregates;
namespace Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Commands;
public record RegisterPaidAdministratorCommand(Guid PurchaseId,string PurchaseToken,string Password,string FullName,string MillName,string MillLocation):ICommand<Result<User>>;
