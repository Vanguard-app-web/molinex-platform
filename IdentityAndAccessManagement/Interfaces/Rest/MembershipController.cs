using Cortex.Mediator;
using Microsoft.AspNetCore.Mvc;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Aggregates;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Commands;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.ValueObjects;
using Molinex.Platform.IdentityAndAccessManagement.Application.QueryServices;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Queries;
using Molinex.Platform.IdentityAndAccessManagement.Interfaces.Rest.Resources;
using Molinex.Platform.IdentityAndAccessManagement.Interfaces.Rest.Transform;
using Molinex.Platform.IdentityAndAccessManagement.Infrastructure.Pipeline.Middleware.Attributes;
using Factory=Molinex.Platform.Shared.Interfaces.Rest.ProblemDetails.ProblemDetailsFactory;
namespace Molinex.Platform.IdentityAndAccessManagement.Interfaces.Rest;
[ApiController,Route("api/v1/iam"),Tags("Identity and Access Management")]
public class MembershipController(IMediator mediator,IUserQueryService users,Factory errors):ControllerBase {
 User Current => (User)HttpContext.Items[AuthorizeAttribute.UserItemKey]!;
 IActionResult Outcome(Result<User> r)=>r.Match<IActionResult>(u=>Ok(MemberAssembler.ToResource(u)),e=>errors.ToActionResult(this,e));
 [HttpPost("sign-in"),ProducesResponseType<SessionResource>(200),ProducesResponseType<ProblemDetails>(401),ProducesResponseType<ProblemDetails>(400)]
 public async Task<IActionResult> SignIn(SignInResource r,CancellationToken t){var result=await mediator.SendCommandAsync<SignInCommand,Result<AuthenticatedUser>>(new(r.Email,r.Password),t);return result.Match<IActionResult>(a=>Ok(new SessionResource(a.User.Id.Value.ToString(),a.Token,a.User.Email.Address,a.User.Role,RolePermissions.For(a.User.Role),a.User.MillId)),e=>errors.ToActionResult(this,e));}
 [Authorize,HttpPost("sign-out"),ProducesResponseType(204)]
 public async Task<IActionResult> SignOut(CancellationToken t){var r=await mediator.SendCommandAsync<EndUserSessionCommand,Result<User>>(new(Current.Id.Value),t);return r.IsSuccess?NoContent():Outcome(r);}
 [Authorize,HttpGet("profile"),ProducesResponseType<MemberResource>(200),ProducesResponseType<ProblemDetails>(401)]
 public IActionResult Profile()=>Ok(MemberAssembler.ToResource(Current));
 [Authorize,HttpPut("profile"),ProducesResponseType<MemberResource>(200),ProducesResponseType<ProblemDetails>(400)]
 public async Task<IActionResult> UpdateProfile(UpdateProfileResource r,CancellationToken t)=>Outcome(await mediator.SendCommandAsync<UpdateMemberCommand,Result<User>>(new(Current.Id.Value,r.FullName,r.JobTitle,r.PhoneNumber),t));
 [Authorize,HttpGet("users"),ProducesResponseType<MemberResource[]>(200),ProducesResponseType<ProblemDetails>(403)]
 public async Task<IActionResult> List(CancellationToken t)=>Current.Role!=Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Aggregates.User.AdministratorRole?ForbidResult():Ok((await users.Handle(new GetUsersByMillQuery(Current.MillId),t)).Select(MemberAssembler.ToResource));
 IActionResult ForbidResult()=>errors.ToActionResult(this,Error.Forbidden("FORBIDDEN","Administrator access required."));
 [Authorize,HttpPost("users"),ProducesResponseType<MemberResource>(201),ProducesResponseType<ProblemDetails>(400),ProducesResponseType<ProblemDetails>(403),ProducesResponseType<ProblemDetails>(409)]
 public async Task<IActionResult> Register(RegisterMemberResource r,CancellationToken t){if(Current.Role!=Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Aggregates.User.AdministratorRole)return ForbidResult();var result=await mediator.SendCommandAsync<RegisterMemberCommand,Result<User>>(new(r.Email,r.Password,r.FullName,r.Role,Current.MillId,r.JobTitle,r.PhoneNumber),t);return result.Match<IActionResult>(u=>StatusCode(201,MemberAssembler.ToResource(u)),e=>errors.ToActionResult(this,e));}
 [Authorize,HttpPut("users/{id:long}"),ProducesResponseType<MemberResource>(200),ProducesResponseType<ProblemDetails>(404)]
 public async Task<IActionResult> Update(long id,UpdateProfileResource r,CancellationToken t){if(Current.Role!=Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Aggregates.User.AdministratorRole)return ForbidResult();var u=await users.Handle(new GetUserByIdForMillQuery(id,Current.MillId),t);if(u==null)return NotFound();return Outcome(await mediator.SendCommandAsync<UpdateMemberCommand,Result<User>>(new(id,r.FullName,r.JobTitle,r.PhoneNumber),t));}
 [Authorize,HttpPut("users/{id:long}/role"),ProducesResponseType<MemberResource>(200),ProducesResponseType<ProblemDetails>(409)]
 public async Task<IActionResult> Assign(long id,AssignRoleResource r,CancellationToken t){if(Current.Role!=Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Aggregates.User.AdministratorRole)return ForbidResult();var u=await users.Handle(new GetUserByIdForMillQuery(id,Current.MillId),t);if(u==null)return NotFound();return Outcome(await mediator.SendCommandAsync<AssignMemberRoleCommand,Result<User>>(new(id,r.Role),t));}
}
