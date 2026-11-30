namespace Molinex.Platform.ProductionManagement.Interfaces.Rest.Resources;

public record CreateProductionRecordResource(
    long BatchId,
    string ProcessName,
    decimal ProcessedWeight,
    string Unit,
    DateTime StartedAt,
    DateTime? FinishedAt,
    string Status);

public record UpdateProductionRecordResource(
    long BatchId,
    string ProcessName,
    decimal ProcessedWeight,
    string Unit,
    DateTime StartedAt,
    DateTime? FinishedAt,
    string Status);

public record ProductionRecordResource(
    long Id,
    long BatchId,
    string ProcessName,
    decimal ProcessedWeight,
    string Unit,
    DateTime StartedAt,
    DateTime? FinishedAt,
    string Status);
