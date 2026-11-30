using Molinex.Platform.OperationalIntelligence.Domain.Model.Aggregates;
using Molinex.Platform.OperationalIntelligence.Interfaces.Rest.Resources;

namespace Molinex.Platform.OperationalIntelligence.Interfaces.Rest.Transform;

public static class OperationalResourceAssembler
{
    public static OperationalReadingResource ToResource(OperationalReading reading) =>
        new(reading.Id, reading.MachineId, reading.Metric, reading.Unit, reading.Value, reading.RecordedAt,
            reading.Anomalous, reading.Minimum, reading.Maximum, true);

    public static OperationalAlertResource ToResource(OperationalAlert alert) =>
        new(alert.Id, alert.ReadingId, alert.MachineId, alert.Message, alert.Status, alert.NotificationStatus);
}
