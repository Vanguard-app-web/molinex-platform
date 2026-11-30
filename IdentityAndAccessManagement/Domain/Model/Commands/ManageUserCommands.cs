using Cortex.Mediator.Commands;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Aggregates;
namespace Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Commands;
public record RegisterMemberCommand(string Email,string Password,string FullName,string Role,long MillId,string JobTitle="",string PhoneNumber="") : ICommand<Result<User>>;
public record UpdateMemberCommand(long UserId,string FullName,string JobTitle,string PhoneNumber) : ICommand<Result<User>>;
public record AssignMemberRoleCommand(long UserId,string Role) : ICommand<Result<User>>;
public record EndUserSessionCommand(long UserId) : ICommand<Result<User>>;
