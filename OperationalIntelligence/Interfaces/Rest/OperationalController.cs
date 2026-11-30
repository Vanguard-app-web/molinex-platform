using Cortex.Mediator;
using Microsoft.AspNetCore.Mvc;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Aggregates;
using Molinex.Platform.IdentityAndAccessManagement.Infrastructure.Pipeline.Middleware.Attributes;
using Molinex.Platform.OperationalIntelligence.Application.QueryServices;
using Molinex.Platform.OperationalIntelligence.Domain.Model.Aggregates;
using Molinex.Platform.OperationalIntelligence.Domain.Model.Commands;
using Molinex.Platform.OperationalIntelligence.Interfaces.Rest.Resources;
using Molinex.Platform.OperationalIntelligence.Interfaces.Rest.Transform;
using Factory = Molinex.Platform.Shared.Interfaces.Rest.ProblemDetails.ProblemDetailsFactory;

namespace Molinex.Platform.OperationalIntelligence.Interfaces.Rest;

[ApiController, Authorize, Route("api/v1"), Tags("Operational Intelligence")]
public class OperationalController(IMediator mediator, IOperationalQueryService queries, Factory errors) : ControllerBase
{
    private IActionResult? RequireMaintenanceRole()
    {
        if (HttpContext.Items[AuthorizeAttribute.UserItemKey] is not User { Active: true } user)
            return errors.ToActionResult(this, SharedErrors.Unauthorized);
        // Accept the existing Administrator role and the canonical codes from the pending IAM feature.
        return user.Role is "Administrator" or "ADMINISTRATOR" or "MAINTENANCE_TECHNICIAN"
            ? null
            : errors.ToActionResult(this, Error.Forbidden("OPERATIONS_FORBIDDEN",
                "Only an administrator or maintenance technician can modify readings and alerts."));
    }

    [HttpGet("operational-readings")]
    [ProducesResponseType<OperationalReadingResource[]>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Readings(CancellationToken cancellationToken,
        [FromHeader(Name = "Accept-Language")] string? acceptLanguage = null) =>
        Ok((await queries.Readings(cancellationToken)).Select(OperationalResourceAssembler.ToResource));

    [HttpPost("operational-readings")]
    [ProducesResponseType<OperationalReadingResource>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Record(ReadingResource resource, CancellationToken cancellationToken,
        [FromHeader(Name = "Accept-Language")] string? acceptLanguage = null)
    {
        if (RequireMaintenanceRole() is { } denied) return denied;
        var result = await mediator.SendCommandAsync<RecordOperationalReadingCommand, Result<OperationalReading>>(
            new(resource.MachineId, resource.Metric, resource.Unit, resource.Value, resource.RecordedAt),
            cancellationToken);
        return result.Match<IActionResult>(reading => StatusCode(201, OperationalResourceAssembler.ToResource(reading)),
            error => errors.ToActionResult(this, error));
    }

    [HttpGet("operational-alerts")]
    [ProducesResponseType<OperationalAlertResource[]>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Alerts(CancellationToken cancellationToken,
        [FromHeader(Name = "Accept-Language")] string? acceptLanguage = null) =>
        Ok((await queries.Alerts(cancellationToken)).Select(OperationalResourceAssembler.ToResource));

    [HttpPut("operational-alerts/{id:long}/acknowledgement")]
    [ProducesResponseType<OperationalAlertResource>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Acknowledge(long id, CancellationToken cancellationToken,
        [FromHeader(Name = "Accept-Language")] string? acceptLanguage = null)
    {
        if (RequireMaintenanceRole() is { } denied) return denied;
        var result = await mediator.SendCommandAsync<AcknowledgeAlertCommand, Result<OperationalAlert>>(
            new(id), cancellationToken);
        return result.Match<IActionResult>(alert => Ok(OperationalResourceAssembler.ToResource(alert)),
            error => errors.ToActionResult(this, error));
    }
}
