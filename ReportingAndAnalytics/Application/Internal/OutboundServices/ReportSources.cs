using Molinex.Platform.ProductionManagement.Interfaces.Acl;
using Molinex.Platform.QualityAndYieldControl.Interfaces.Acl;
using Molinex.Platform.ReportingAndAnalytics.Application.OutboundServices;

namespace Molinex.Platform.ReportingAndAnalytics.Application.Internal.OutboundServices;

public class ReportSources(IProductionContextFacade production, IQualityContextFacade quality) : IReportSources
{
    public async Task<IReadOnlyList<ProductionPoint>> Production(
        DateTime from, DateTime to, CancellationToken cancellationToken)
    {
        var records = await production.FetchProductionRecords(null, from, to, cancellationToken);
        return records.Select(record => new ProductionPoint(
            record.ProductionRecordId,
            record.StartedAt,
            record.ProcessedWeightValue * (record.ProcessedWeightUnit == "METRIC_TON" ? 1000m : 1m))).ToArray();
    }

    public async Task<QualityTotals> Quality(long[] productionRecordIds, CancellationToken cancellationToken)
    {
        var snapshot = await quality.Summarize(productionRecordIds, cancellationToken);
        return new QualityTotals(snapshot.Assessments, snapshot.WasteKilograms);
    }
}
