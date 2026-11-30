using System.Text.Json;
using Cortex.Mediator.Commands;
using Molinex.Platform.ReportingAndAnalytics.Application.CommandServices;
using Molinex.Platform.ReportingAndAnalytics.Application.QueryServices;
using Molinex.Platform.ReportingAndAnalytics.Domain.Model.Aggregates;
using Molinex.Platform.ReportingAndAnalytics.Domain.Model.Commands;
using Molinex.Platform.ReportingAndAnalytics.Domain.Repositories;

namespace Molinex.Platform.ReportingAndAnalytics.Application.Internal.CommandServices;

public class ReportCommandService(IReportQueryService query, IReportRepository reports)
    : IReportCommandService, ICommandHandler<GenerateReportCommand, Result<GeneratedReport>>
{
    public async Task<Result<GeneratedReport>> Handle(GenerateReportCommand command, CancellationToken cancellationToken)
    {
        var result = await query.Summary(command.From, command.To, cancellationToken);
        if (result.IsFailure)
            return Result<GeneratedReport>.Failure(result.Error);

        var report = new GeneratedReport(command.From, command.To, JsonSerializer.Serialize(result.Value));
        await reports.Add(report, cancellationToken);
        return Result<GeneratedReport>.Success(report);
    }
}
