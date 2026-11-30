using Molinex.Platform.QualityAndYieldControl.Domain.Model.ValueObjects;
using Molinex.Platform.QualityAndYieldControl.Domain.Repositories;
using Molinex.Platform.QualityAndYieldControl.Interfaces.Acl;

namespace Molinex.Platform.QualityAndYieldControl.Application.Internal.QueryServices;

public class QualityContextFacade(
    IQualityAssessmentRepository qualityAssessmentRepository,
    IWasteRecordRepository wasteRecordRepository) : IQualityContextFacade
{
    public async Task<QualitySnapshot> Summarize(long[] productionRecordIds, CancellationToken cancellationToken)
    {
        var recordIds = productionRecordIds.Select(id => new ProductionRecordId(id)).ToArray();
        var assessments = await qualityAssessmentRepository.ListByProductionRecordsAsync(recordIds, cancellationToken);
        var wasteRecords = await wasteRecordRepository.ListByProductionRecordsAsync(recordIds, cancellationToken);

        return new QualitySnapshot(assessments.Count, wasteRecords.Sum(record => record.Quantity.ToKilograms()));
    }
}
