using System.Text.Json;
using Molinex.Platform.ReportingAndAnalytics.Application.QueryServices;
using Molinex.Platform.ReportingAndAnalytics.Domain.Model.Aggregates;
using Molinex.Platform.ReportingAndAnalytics.Interfaces.Rest.Resources;

namespace Molinex.Platform.ReportingAndAnalytics.Interfaces.Rest.Transform;

public static class ReportingResourceAssembler
{
    public static ReportSummaryResource ToResource(ReportSummary summary) =>
        new(summary.From, summary.To, summary.Records, summary.ProcessedKilograms,
            summary.QualityAssessments, summary.WasteKilograms, summary.WastePercentage,
            summary.Trends.Select(ToResource).ToArray());

    public static GeneratedReportResource ToResource(GeneratedReport report)
    {
        var summary = JsonSerializer.Deserialize<ReportSummary>(report.SummaryJson)
                      ?? throw new JsonException("The stored report summary is invalid.");
        return new GeneratedReportResource(report.Id, report.From, report.To, report.CreatedAt, ToResource(summary));
    }

    public static GeneratedReportCreatedResource ToCreatedResource(GeneratedReport report) =>
        new(report.Id, report.From, report.To);

    private static TrendPointResource ToResource(TrendPoint point) =>
        new(point.Date, point.Records, point.ProcessedKilograms);
}
