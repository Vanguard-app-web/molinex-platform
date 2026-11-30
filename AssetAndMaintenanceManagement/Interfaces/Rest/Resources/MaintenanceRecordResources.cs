namespace Molinex.Platform.AssetAndMaintenanceManagement.Interfaces.Rest.Resources;

public record CreateMaintenanceRecordResource(
    long MachineId,
    string Type,
    DateTime PerformedAt,
    string Description,
    string? TechnicianId,
    string TechnicianName,
    string? AnomalyId,
    string? Failure,
    string? Cause,
    string? ActionTaken,
    int? DowntimeMinutes);

public record MaintenanceRecordResource(
    long Id,
    long MachineId,
    string Type,
    DateTime PerformedAt,
    string Description,
    string? TechnicianId,
    string TechnicianName,
    string? AnomalyId,
    string? Failure,
    string? Cause,
    string? ActionTaken,
    int? DowntimeMinutes);
