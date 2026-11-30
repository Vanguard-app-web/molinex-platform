using Cortex.Mediator;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Molinex.Platform.IdentityAndAccessManagement.Infrastructure.Pipeline.Middleware.Attributes;
using Molinex.Platform.ReportingAndAnalytics.Application.QueryServices;
using Molinex.Platform.ReportingAndAnalytics.Domain.Model.Aggregates;
using Molinex.Platform.ReportingAndAnalytics.Domain.Model.Commands;
using Molinex.Platform.ReportingAndAnalytics.Interfaces.Rest.Resources;
using Molinex.Platform.ReportingAndAnalytics.Interfaces.Rest.Transform;
using ProblemDetailsFactory = Molinex.Platform.Shared.Interfaces.Rest.ProblemDetails.ProblemDetailsFactory;

namespace Molinex.Platform.ReportingAndAnalytics.Interfaces.Rest;

[ApiController]
[Authorize]
[ReportAdministrator]
[Route("api/v1/reports")]
[Tags("Reporting and Analytics")]
public class ReportsController(IMediator mediator, IReportQueryService queries, ProblemDetailsFactory errors)
    : ControllerBase
{
    [HttpGet("summary")]
    [ProducesResponseType<ReportSummaryResource>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Summary(
        [FromQuery, BindRequired] DateTime from, [FromQuery, BindRequired] DateTime to,
        CancellationToken cancellationToken,
        [FromHeader(Name = "Accept-Language")] string? acceptLanguage = null)
    {
        var result = await queries.Summary(from, to, cancellationToken);
        return result.Match<IActionResult>(value => Ok(ReportingResourceAssembler.ToResource(value)),
            error => errors.ToActionResult(this, error));
    }

    [HttpGet]
    [ProducesResponseType<GeneratedReportResource[]>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Reports(CancellationToken cancellationToken,
        [FromHeader(Name = "Accept-Language")] string? acceptLanguage = null)
    {
        var reports = await queries.List(cancellationToken);
        return Ok(reports.Select(ReportingResourceAssembler.ToResource));
    }

    [HttpPost]
    [ProducesResponseType<GeneratedReportCreatedResource>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Generate(ReportPeriodResource period, CancellationToken cancellationToken,
        [FromHeader(Name = "Accept-Language")] string? acceptLanguage = null)
    {
        var command = new GenerateReportCommand(period.From, period.To);
        var result = await mediator.SendCommandAsync<GenerateReportCommand, Result<GeneratedReport>>(
            command, cancellationToken);

        return result.Match<IActionResult>(
            report => StatusCode(StatusCodes.Status201Created, ReportingResourceAssembler.ToCreatedResource(report)),
            error => errors.ToActionResult(this, error));
    }
}
