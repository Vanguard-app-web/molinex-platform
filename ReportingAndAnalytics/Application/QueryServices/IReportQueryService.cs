using Molinex.Platform.ReportingAndAnalytics.Domain.Model.Aggregates;

namespace Molinex.Platform.ReportingAndAnalytics.Application.QueryServices;

public record TrendPoint(DateTime Date, int Records, decimal ProcessedKilograms);

public record ReportSummary(
    DateTime From, DateTime To, int Records, decimal ProcessedKilograms,
    int QualityAssessments, decimal WasteKilograms, decimal? WastePercentage, TrendPoint[] Trends);

public interface IReportQueryService
{
    Task<Result<ReportSummary>> Summary(DateTime from, DateTime to, CancellationToken cancellationToken);
    Task<IReadOnlyList<GeneratedReport>> List(CancellationToken cancellationToken);
}
