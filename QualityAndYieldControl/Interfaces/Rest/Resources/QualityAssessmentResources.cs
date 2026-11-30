namespace Molinex.Platform.QualityAndYieldControl.Interfaces.Rest.Resources;

public record QualityMeasurementResource(
    string Indicator,
    decimal Value,
    decimal ExpectedMinimum,
    decimal ExpectedMaximum);

public record CreateQualityAssessmentResource(
    long ProductionRecordId,
    List<QualityMeasurementResource> Measurements,
    DateTime AssessedAt);

public record QualityAssessmentResource(
    long Id,
    long ProductionRecordId,
    IEnumerable<QualityMeasurementResource> Measurements,
    DateTime AssessedAt);
