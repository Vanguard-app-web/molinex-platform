namespace Molinex.Platform.ReportingAndAnalytics.Domain.Model.Aggregates;

public class GeneratedReport : AuditableAggregateRoot
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public DateTime From { get; private set; }
    public DateTime To { get; private set; }
    public string SummaryJson { get; private set; } = "{}";

    private GeneratedReport() { }

    public GeneratedReport(DateTime from, DateTime to, string summaryJson)
    {
        Guard.Against(!IsValidPeriod(from, to), InvalidPeriod);
        From = from;
        To = to;
        SummaryJson = summaryJson;
    }

    internal static bool IsValidPeriod(DateTime from, DateTime to) =>
        from <= to && to - from <= TimeSpan.FromDays(366);

    internal static Error InvalidPeriod =>
        Error.Validation("INVALID_REPORT_PERIOD", "Choose a period up to 366 days.");
}
