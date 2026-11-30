using Molinex.Platform.ReportingAndAnalytics.Domain.Model.Aggregates;
using Molinex.Platform.ReportingAndAnalytics.Domain.Model.Commands;

namespace Molinex.Platform.ReportingAndAnalytics.Application.CommandServices;

public interface IReportCommandService
{
    Task<Result<GeneratedReport>> Handle(GenerateReportCommand command, CancellationToken cancellationToken);
}
