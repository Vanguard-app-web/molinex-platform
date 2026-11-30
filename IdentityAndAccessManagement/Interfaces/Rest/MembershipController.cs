using Cortex.Mediator;
using Microsoft.AspNetCore.Mvc;
using Molinex.Platform.IdentityAndAccessManagement.Application.QueryServices;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Commands;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Queries;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.ValueObjects;
using Molinex.Platform.IdentityAndAccessManagement.Infrastructure.Pipeline.Middleware.Attributes;
using Molinex.Platform.IdentityAndAccessManagement.Interfaces.Rest.Resources;
using Molinex.Platform.IdentityAndAccessManagement.Interfaces.Rest.Transform;
using Factory = Molinex.Platform.Shared.Interfaces.Rest.ProblemDetails.ProblemDetailsFactory;
using DomainUser = Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Aggregates.User;

namespace Molinex.Platform.IdentityAndAccessManagement.Interfaces.Rest;

[ApiController, Route("api/v1/iam"), Tags("Identity and Access Management")]
public class MembershipController(IMediator mediator, IUserQueryService users, Factory errors) : ControllerBase
{
    private DomainUser Current => (DomainUser)HttpContext.Items[AuthorizeAttribute.UserItemKey]!;

    [HttpPost("sign-in")]
    [ProducesResponseType<SessionResource>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> SignIn(SignInResource resource, CancellationToken cancellationToken,
        [FromHeader(Name = "Accept-Language")] string? acceptLanguage = null)
    {
        var result = await mediator.SendCommandAsync<SignInCommand, Result<AuthenticatedUser>>(
            new SignInCommand(resource.Email, resource.Password), cancellationToken);
        return result.Match<IActionResult>(authenticated => Ok(new SessionResource(
                authenticated.User.Id.Value.ToString(), authenticated.Token, authenticated.User.Email.Address,
                authenticated.User.Role, RolePermissions.For(authenticated.User.Role), authenticated.User.MillId)),
            error => errors.ToActionResult(this, error));
    }

    [Authorize, HttpPost("sign-out")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SignOut(CancellationToken cancellationToken,
        [FromHeader(Name = "Accept-Language")] string? acceptLanguage = null)
    {
        var result = await mediator.SendCommandAsync<EndUserSessionCommand, Result<DomainUser>>(
            new EndUserSessionCommand(Current.Id.Value), cancellationToken);
        return result.IsSuccess ? NoContent() : Outcome(result);
    }

    [Authorize, HttpGet("profile")]
    [ProducesResponseType<MemberResource>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public IActionResult Profile([FromHeader(Name = "Accept-Language")] string? acceptLanguage = null) =>
        Ok(MemberAssembler.ToResource(Current));

    [Authorize, HttpPut("profile")]
    [ProducesResponseType<MemberResource>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpdateProfile(UpdateProfileResource resource, CancellationToken cancellationToken,
        [FromHeader(Name = "Accept-Language")] string? acceptLanguage = null) =>
        Outcome(await mediator.SendCommandAsync<UpdateMemberCommand, Result<DomainUser>>(
            new UpdateMemberCommand(Current.Id.Value, resource.FullName, resource.JobTitle, resource.PhoneNumber),
            cancellationToken));

    [Authorize, HttpGet("users")]
    [ProducesResponseType<MemberResource[]>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> List(CancellationToken cancellationToken,
        [FromHeader(Name = "Accept-Language")] string? acceptLanguage = null) =>
        Current.Role != DomainUser.AdministratorRole
            ? ForbidResult()
            : Ok((await users.Handle(new GetUsersByMillQuery(Current.MillId), cancellationToken))
                .Select(MemberAssembler.ToResource));

    [Authorize, HttpPost("users")]
    [ProducesResponseType<MemberResource>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(RegisterMemberResource resource, CancellationToken cancellationToken,
        [FromHeader(Name = "Accept-Language")] string? acceptLanguage = null)
    {
        if (Current.Role != DomainUser.AdministratorRole) return ForbidResult();
        var result = await mediator.SendCommandAsync<RegisterMemberCommand, Result<DomainUser>>(
            new RegisterMemberCommand(resource.Email, resource.Password, resource.FullName, resource.Role,
                Current.MillId, resource.JobTitle, resource.PhoneNumber), cancellationToken);
        return result.Match<IActionResult>(user => StatusCode(201, MemberAssembler.ToResource(user)),
            error => errors.ToActionResult(this, error));
    }

    [Authorize, HttpPut("users/{id:long}")]
    [ProducesResponseType<MemberResource>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(long id, UpdateProfileResource resource,
        CancellationToken cancellationToken,
        [FromHeader(Name = "Accept-Language")] string? acceptLanguage = null)
    {
        if (Current.Role != DomainUser.AdministratorRole) return ForbidResult();
        if (await users.Handle(new GetUserByIdForMillQuery(id, Current.MillId), cancellationToken) is null)
            return NotFound();
        return Outcome(await mediator.SendCommandAsync<UpdateMemberCommand, Result<DomainUser>>(
            new UpdateMemberCommand(id, resource.FullName, resource.JobTitle, resource.PhoneNumber),
            cancellationToken));
    }

    [Authorize, HttpPut("users/{id:long}/role")]
    [ProducesResponseType<MemberResource>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Assign(long id, AssignRoleResource resource, CancellationToken cancellationToken,
        [FromHeader(Name = "Accept-Language")] string? acceptLanguage = null)
    {
        if (Current.Role != DomainUser.AdministratorRole) return ForbidResult();
        if (await users.Handle(new GetUserByIdForMillQuery(id, Current.MillId), cancellationToken) is null)
            return NotFound();
        return Outcome(await mediator.SendCommandAsync<AssignMemberRoleCommand, Result<DomainUser>>(
            new AssignMemberRoleCommand(id, resource.Role), cancellationToken));
    }

    private IActionResult Outcome(Result<DomainUser> result) =>
        result.Match<IActionResult>(user => Ok(MemberAssembler.ToResource(user)),
            error => errors.ToActionResult(this, error));

    private IActionResult ForbidResult() =>
        errors.ToActionResult(this, Error.Forbidden("FORBIDDEN", "Administrator access required."));
}
