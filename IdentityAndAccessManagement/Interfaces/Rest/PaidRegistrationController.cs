using System.ComponentModel.DataAnnotations;
using Cortex.Mediator;
using Microsoft.AspNetCore.Mvc;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Aggregates;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Commands;
using Molinex.Platform.IdentityAndAccessManagement.Interfaces.Rest.Resources;
using Molinex.Platform.IdentityAndAccessManagement.Interfaces.Rest.Transform;
using Factory = Molinex.Platform.Shared.Interfaces.Rest.ProblemDetails.ProblemDetailsFactory;

namespace Molinex.Platform.IdentityAndAccessManagement.Interfaces.Rest;

[ApiController, Route("api/v1/iam"), Tags("Identity and Access Management")]
public class PaidRegistrationController(IMediator mediator, Factory errors) : ControllerBase
{
    [HttpPost("sign-up")]
    [ProducesResponseType<MemberResource>(201)]
    [ProducesResponseType<ProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(403)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<IActionResult> SignUp(PaidRegistrationResource resource,
        [FromHeader(Name = "X-Purchase-Token")] string token, CancellationToken cancellationToken,
        [FromHeader(Name = "Accept-Language")] string? acceptLanguage = null)
    {
        var result = await mediator.SendCommandAsync<RegisterPaidAdministratorCommand, Result<User>>(
            new(resource.PurchaseId, token, resource.Password, resource.FullName,
                resource.MillName, resource.MillLocation), cancellationToken);
        return result.Match<IActionResult>(
            user => StatusCode(201, MemberAssembler.ToResource(user)),
            error => errors.ToActionResult(this, error));
    }
}

public record PaidRegistrationResource(
    Guid PurchaseId,
    [Required, MinLength(12), MaxLength(72)] string Password,
    [Required] string FullName,
    [Required] string MillName,
    [Required] string MillLocation);
