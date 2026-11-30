using System.ComponentModel.DataAnnotations;

namespace Molinex.Platform.OperationalIntelligence.Interfaces.Rest.Resources;

public sealed record ReadingResource(
    long MachineId,
    [Required] string Metric,
    [Required] string Unit,
    decimal Value,
    DateTime RecordedAt);

public sealed record OperationalReadingResource(
    long Id, long MachineId, string Metric, string Unit, decimal Value, DateTime RecordedAt,
    bool Anomalous, decimal Minimum, decimal Maximum, bool Illustrative);

public sealed record OperationalAlertResource(
    long Id, long ReadingId, long MachineId, string Message, string Status, string NotificationStatus);
