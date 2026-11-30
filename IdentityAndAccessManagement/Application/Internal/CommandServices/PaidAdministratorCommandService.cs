using Cortex.Mediator.Commands;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Commands;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Aggregates;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.ValueObjects;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Repositories;
using Molinex.Platform.IdentityAndAccessManagement.Application.OutboundServices;
using Molinex.Platform.IdentityAndAccessManagement.Application.Internal.OutboundServices;
using Molinex.Platform.Shared.Application.Context;
namespace Molinex.Platform.IdentityAndAccessManagement.Application.Internal.CommandServices;
public class PaidAdministratorCommandService(IPaidPurchaseService paid,IUserRepository users,IRiceMillRepository mills,IHashingService hashing,ICurrentMillContextAccessor currentMill):ICommandHandler<RegisterPaidAdministratorCommand,Result<User>> {
 public async Task<Result<User>> Handle(RegisterPaidAdministratorCommand c,CancellationToken t){
  var email=await paid.Email(c.PurchaseId,c.PurchaseToken,t);if(email==null)return Result<User>.Failure(Error.Forbidden("PURCHASE_NOT_PAID","Payment has not been verified or recovery token is invalid."));
  if(c.Password.Length<12||c.Password.Length>72)return Result<User>.Failure(Error.Validation("INVALID_PASSWORD","Use 12 to 72 characters."));
  if(await users.FindByEmailAsync(new EmailAddress(email),t)!=null)return Result<User>.Failure(Error.Conflict("DUPLICATE_EMAIL","Email is already registered."));
  try{var id=System.Security.Cryptography.RandomNumberGenerator.GetInt32(100000, int.MaxValue);currentMill.Set(id);var mill=new RiceMill(id,c.MillName,c.MillLocation);var user=User.Register(new EmailAddress(email),hashing.HashPassword(c.Password),c.FullName,User.AdministratorRole,id);await mills.Add(mill,t);await users.AddAsync(user,t);await paid.Claim(c.PurchaseId,c.PurchaseToken,id,t);return Result<User>.Success(user);}catch(DomainRuleException e){return Result<User>.Failure(e.Error);}
 }
}
