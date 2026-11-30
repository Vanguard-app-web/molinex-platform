namespace Molinex.Platform.AssetAndMaintenanceManagement.Interfaces.Rest.Resources;

public record CreateMachineResource(string Code, string Name, string Model, string Status, DateTime? StatusChangedAt);

public record MachineResource(
    long Id,
    string Code,
    string Name,
    string Model,
    string Status,
    DateTime StatusChangedAt);

/// <param name="Pending">Always <c>false</c>: every machine is registered with the date of its status.</param>
public record MachineStatusResource(long Id, string Status, DateTime StatusChangedAt, bool Pending);
