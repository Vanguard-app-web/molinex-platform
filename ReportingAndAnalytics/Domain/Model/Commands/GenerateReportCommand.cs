using Cortex.Mediator.Commands;
using Molinex.Platform.ReportingAndAnalytics.Domain.Model.Aggregates;

namespace Molinex.Platform.ReportingAndAnalytics.Domain.Model.Commands;

public record GenerateReportCommand(DateTime From, DateTime To) : ICommand<Result<GeneratedReport>>;
