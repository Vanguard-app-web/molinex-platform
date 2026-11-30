namespace Molinex.Platform.QualityAndYieldControl.Interfaces.Rest.Resources;

public record CreateWasteRecordResource(
    long ProductionRecordId,
    decimal QuantityValue,
    string QuantityUnit,
    decimal? BaseWeightValue,
    string? BaseWeightUnit,
    DateTime RecordedAt);

public record WasteRecordResource(
    long Id,
    long ProductionRecordId,
    decimal QuantityValue,
    string QuantityUnit,
    decimal? BaseWeightValue,
    string? BaseWeightUnit,
    decimal? Percentage,
    DateTime RecordedAt);
