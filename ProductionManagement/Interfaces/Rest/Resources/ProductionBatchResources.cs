namespace Molinex.Platform.ProductionManagement.Interfaces.Rest.Resources;

public record CreateProductionBatchResource(
    string Code,
    long ReceptionId,
    DateTime RegisteredAt);

public record ProductionBatchResource(long Id, string Code, long ReceptionId, DateTime RegisteredAt);
