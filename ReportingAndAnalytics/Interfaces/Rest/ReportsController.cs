using System.Text.Json;
using Cortex.Mediator;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Molinex.Platform.IdentityAndAccessManagement.Infrastructure.Pipeline.Middleware.Attributes;
using Molinex.Platform.ReportingAndAnalytics.Application.QueryServices;
using Molinex.Platform.ReportingAndAnalytics.Domain.Model.Aggregates;
using Molinex.Platform.ReportingAndAnalytics.Domain.Model.Commands;
using ProblemDetailsFactory = Molinex.Platform.Shared.Interfaces.Rest.ProblemDetails.ProblemDetailsFactory;

namespace Molinex.Platform.ReportingAndAnalytics.Interfaces.Rest;

public record ReportPeriodResource(DateTime From, DateTime To);

[ApiController]
[Authorize]
[ReportAdministrator]
[Route("api/v1/reports")]
[Tags("Reporting and Analytics")]
public class ReportsController(IMediator mediator, IReportQueryService queries, ProblemDetailsFactory errors)
    : ControllerBase
{
    [HttpGet("summary")]
    [ProducesResponseType<ReportSummary>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Summary(
        [FromQuery, BindRequired] DateTime from, [FromQuery, BindRequired] DateTime to,
        CancellationToken cancellationToken)
    {
        var result = await queries.Summary(from, to, cancellationToken);
        return result.Match<IActionResult>(value => Ok(value), error => errors.ToActionResult(this, error));
    }

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Reports(CancellationToken cancellationToken)
    {
        var reports = await queries.List(cancellationToken);
        return Ok(reports.Select(report => new
        {
            report.Id,
            report.From,
            report.To,
            report.CreatedAt,
            Summary = JsonSerializer.Deserialize<JsonElement>(report.SummaryJson)
        }));
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Generate(ReportPeriodResource period, CancellationToken cancellationToken)
    {
        var command = new GenerateReportCommand(period.From, period.To);
        var result = await mediator.SendCommandAsync<GenerateReportCommand, Result<GeneratedReport>>(
            command, cancellationToken);

        return result.Match<IActionResult>(
            report => StatusCode(StatusCodes.Status201Created, new { report.Id, report.From, report.To }),
            error => errors.ToActionResult(this, error));
    }
}
