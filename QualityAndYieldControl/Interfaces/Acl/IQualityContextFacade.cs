namespace Molinex.Platform.QualityAndYieldControl.Interfaces.Acl;

public record QualitySnapshot(int Assessments, decimal WasteKilograms);

public interface IQualityContextFacade
{
    Task<QualitySnapshot> Summarize(long[] productionRecordIds, CancellationToken cancellationToken);
}
