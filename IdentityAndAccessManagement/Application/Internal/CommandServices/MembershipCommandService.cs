using Cortex.Mediator.Commands;
using Molinex.Platform.IdentityAndAccessManagement.Application.CommandServices;
using Molinex.Platform.IdentityAndAccessManagement.Application.Internal.OutboundServices;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Aggregates;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Commands;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.ValueObjects;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Repositories;
namespace Molinex.Platform.IdentityAndAccessManagement.Application.Internal.CommandServices;
public class MembershipCommandService(IUserRepository users,IHashingService hashing) : IMembershipCommandService,
 ICommandHandler<RegisterMemberCommand,Result<User>>, ICommandHandler<UpdateMemberCommand,Result<User>>,
 ICommandHandler<AssignMemberRoleCommand,Result<User>>, ICommandHandler<EndUserSessionCommand,Result<User>> {
 static readonly Error Missing=Error.NotFound("USER_NOT_FOUND","User not found.");
 public async Task<Result<User>> Handle(RegisterMemberCommand c,CancellationToken t) {
  try {
   if(c.Password.Length<12 || c.Password.Length>72)return Result<User>.Failure(Error.Validation("INVALID_INPUT","Password must contain 12 to 72 characters."));
   var email=new EmailAddress(c.Email);
   if(await users.FindByEmailAsync(email,t)!=null)return Result<User>.Failure(Error.Conflict("DUPLICATE_EMAIL","Email already registered."));
   var user=User.Register(email,hashing.HashPassword(c.Password),c.FullName,c.Role,c.MillId);
   user.UpdateProfile(c.FullName,c.JobTitle,c.PhoneNumber);await users.AddAsync(user,t);return Result<User>.Success(user);
  }catch(DomainRuleException e){return Result<User>.Failure(e.Error);}
 }
 public async Task<Result<User>> Handle(UpdateMemberCommand c,CancellationToken t){
  var u=await users.FindByIdAsync(c.UserId,t);if(u==null)return Result<User>.Failure(Missing);
  try{u.UpdateProfile(c.FullName,c.JobTitle,c.PhoneNumber);return Result<User>.Success(u);}catch(DomainRuleException e){return Result<User>.Failure(e.Error);}
 }
 public async Task<Result<User>> Handle(AssignMemberRoleCommand c,CancellationToken t){
  var u=await users.FindByIdAsync(c.UserId,t);if(u==null)return Result<User>.Failure(Missing);
  var all=await users.ListAsync(t);
  if(u.Role==User.AdministratorRole && c.Role!=User.AdministratorRole && all.Count(x=>x.Active && x.Role==User.AdministratorRole && x.MillId==u.MillId)<=1)
   return Result<User>.Failure(Error.Conflict("LAST_ADMINISTRATOR","The last administrator cannot lose their role."));
  try{u.AssignRole(c.Role);return Result<User>.Success(u);}catch(DomainRuleException e){return Result<User>.Failure(e.Error);}
 }
 public async Task<Result<User>> Handle(EndUserSessionCommand c,CancellationToken t){var u=await users.FindByIdAsync(c.UserId,t);if(u==null)return Result<User>.Failure(Missing);u.EndSessions();return Result<User>.Success(u);}
}
