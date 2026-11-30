namespace Molinex.Platform.ReportingAndAnalytics.Application.OutboundServices;

public record ProductionPoint(long Id, DateTime Date, decimal Kilograms);
public record QualityTotals(int Assessments, decimal WasteKilograms);

public interface IReportSources
{
    Task<IReadOnlyList<ProductionPoint>> Production(DateTime from, DateTime to, CancellationToken cancellationToken);
    Task<QualityTotals> Quality(long[] productionRecordIds, CancellationToken cancellationToken);
}
