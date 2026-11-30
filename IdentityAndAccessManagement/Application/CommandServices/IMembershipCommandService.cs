using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Aggregates;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Commands;
namespace Molinex.Platform.IdentityAndAccessManagement.Application.CommandServices;
public interface IMembershipCommandService {
 Task<Result<User>> Handle(RegisterMemberCommand command,CancellationToken token);
 Task<Result<User>> Handle(UpdateMemberCommand command,CancellationToken token);
 Task<Result<User>> Handle(AssignMemberRoleCommand command,CancellationToken token);
 Task<Result<User>> Handle(EndUserSessionCommand command,CancellationToken token);
}
