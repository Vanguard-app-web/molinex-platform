namespace Molinex.Platform.ReportingAndAnalytics.Interfaces.Rest.Resources;

public sealed record ReportPeriodResource(DateTime From, DateTime To);

public sealed record TrendPointResource(DateTime Date, int Records, decimal ProcessedKilograms);

public sealed record ReportSummaryResource(
    DateTime From,
    DateTime To,
    int Records,
    decimal ProcessedKilograms,
    int QualityAssessments,
    decimal WasteKilograms,
    decimal? WastePercentage,
    TrendPointResource[] Trends);

public sealed record GeneratedReportResource(
    Guid Id, DateTime From, DateTime To, DateTime? CreatedAt, ReportSummaryResource Summary);

public sealed record GeneratedReportCreatedResource(Guid Id, DateTime From, DateTime To);
