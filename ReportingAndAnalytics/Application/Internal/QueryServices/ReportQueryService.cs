using Molinex.Platform.ReportingAndAnalytics.Application.OutboundServices;
using Molinex.Platform.ReportingAndAnalytics.Application.QueryServices;
using Molinex.Platform.ReportingAndAnalytics.Domain.Model.Aggregates;
using Molinex.Platform.ReportingAndAnalytics.Domain.Repositories;

namespace Molinex.Platform.ReportingAndAnalytics.Application.Internal.QueryServices;

public class ReportQueryService(IReportSources sources, IReportRepository reports) : IReportQueryService
{
    public async Task<Result<ReportSummary>> Summary(DateTime from, DateTime to, CancellationToken cancellationToken)
    {
        if (!GeneratedReport.IsValidPeriod(from, to))
            return Result<ReportSummary>.Failure(GeneratedReport.InvalidPeriod);

        var records = await sources.Production(from, to, cancellationToken);
        var quality = await sources.Quality(records.Select(record => record.Id).ToArray(), cancellationToken);
        var processedKilograms = records.Sum(record => record.Kilograms);
        decimal? wastePercentage = processedKilograms > 0
            ? Math.Round(quality.WasteKilograms / processedKilograms * 100, 2)
            : null;
        var trends = records.GroupBy(record => record.Date.Date)
            .OrderBy(day => day.Key)
            .Select(day => new TrendPoint(day.Key, day.Count(), day.Sum(record => record.Kilograms)))
            .ToArray();

        return Result<ReportSummary>.Success(new ReportSummary(
            from, to, records.Count, processedKilograms,
            quality.Assessments, quality.WasteKilograms, wastePercentage, trends));
    }

    public Task<IReadOnlyList<GeneratedReport>> List(CancellationToken cancellationToken) =>
        reports.List(cancellationToken);
}
