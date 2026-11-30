namespace Molinex.Platform.QualityAndYieldControl.Interfaces.Rest.Resources;

public record YieldIndicatorResource(
    long ProductionRecordId,
    decimal? YieldPercentage,
    bool Available,
    IEnumerable<decimal?> WastePercentages);

public record YieldIndicatorsResource(
    DateTime? From,
    DateTime? To,
    string Unit,
    IEnumerable<YieldIndicatorResource> Results);

public record RiceCompositionItemResource(
    long ProductionRecordId,
    decimal WholeGrainPercentage,
    decimal BrokenGrainPercentage,
    DateTime AssessedAt);

public record RiceCompositionResource(long BatchId, bool Available, IEnumerable<RiceCompositionItemResource> Results);
