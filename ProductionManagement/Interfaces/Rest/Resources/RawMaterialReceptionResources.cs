namespace Molinex.Platform.ProductionManagement.Interfaces.Rest.Resources;

public record CreateRawMaterialReceptionResource(
    DateTime ReceivedAt,
    string Supplier,
    string Origin,
    decimal Quantity,
    string Unit);

public record RawMaterialReceptionResource(
    long Id,
    DateTime ReceivedAt,
    string Supplier,
    string Origin,
    decimal Quantity,
    string Unit);
