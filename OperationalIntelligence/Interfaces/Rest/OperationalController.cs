using System.ComponentModel.DataAnnotations;
using Cortex.Mediator;
using Microsoft.AspNetCore.Mvc;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Aggregates;
using Molinex.Platform.IdentityAndAccessManagement.Infrastructure.Pipeline.Middleware.Attributes;
using Molinex.Platform.OperationalIntelligence.Application.QueryServices;
using Molinex.Platform.OperationalIntelligence.Domain.Model.Aggregates;
using Molinex.Platform.OperationalIntelligence.Domain.Model.Commands;
using Factory = Molinex.Platform.Shared.Interfaces.Rest.ProblemDetails.ProblemDetailsFactory;

namespace Molinex.Platform.OperationalIntelligence.Interfaces.Rest;

public record ReadingResource(long MachineId, [Required] string Metric, [Required] string Unit,
    decimal Value, DateTime RecordedAt);

[ApiController, Authorize, Route("api/v1"), Tags("Operational Intelligence")]
public class OperationalController(IMediator mediator, IOperationalQueryService queries, Factory errors) : ControllerBase
{
    private static object Resource(OperationalReading reading) => new
    {
        reading.Id, reading.MachineId, reading.Metric, reading.Unit, reading.Value, reading.RecordedAt,
        reading.Anomalous, reading.Minimum, reading.Maximum, illustrative = true
    };

    private static object AlertResource(OperationalAlert alert) => new
    {
        alert.Id, alert.ReadingId, alert.MachineId, alert.Message, alert.Status, alert.NotificationStatus
    };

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
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Readings(CancellationToken cancellationToken) =>
        Ok((await queries.Readings(cancellationToken)).Select(Resource));

    [HttpPost("operational-readings")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Record(ReadingResource resource, CancellationToken cancellationToken)
    {
        if (RequireMaintenanceRole() is { } denied) return denied;
        var result = await mediator.SendCommandAsync<RecordOperationalReadingCommand, Result<OperationalReading>>(
            new(resource.MachineId, resource.Metric, resource.Unit, resource.Value, resource.RecordedAt),
            cancellationToken);
        return result.Match<IActionResult>(reading => StatusCode(201, Resource(reading)),
            error => errors.ToActionResult(this, error));
    }

    [HttpGet("operational-alerts")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Alerts(CancellationToken cancellationToken) =>
        Ok((await queries.Alerts(cancellationToken)).Select(AlertResource));

    [HttpPut("operational-alerts/{id:long}/acknowledgement")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Acknowledge(long id, CancellationToken cancellationToken)
    {
        if (RequireMaintenanceRole() is { } denied) return denied;
        var result = await mediator.SendCommandAsync<AcknowledgeAlertCommand, Result<OperationalAlert>>(
            new(id), cancellationToken);
        return result.Match<IActionResult>(alert => Ok(AlertResource(alert)),
            error => errors.ToActionResult(this, error));
    }
}
