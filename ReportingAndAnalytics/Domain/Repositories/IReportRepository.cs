using Molinex.Platform.ReportingAndAnalytics.Domain.Model.Aggregates;

namespace Molinex.Platform.ReportingAndAnalytics.Domain.Repositories;

public interface IReportRepository
{
    Task Add(GeneratedReport report, CancellationToken cancellationToken);
    Task<IReadOnlyList<GeneratedReport>> List(CancellationToken cancellationToken);
}
