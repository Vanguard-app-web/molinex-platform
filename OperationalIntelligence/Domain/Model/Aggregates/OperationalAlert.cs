using System.Globalization;

namespace Molinex.Platform.OperationalIntelligence.Domain.Model.Aggregates;

public class OperationalAlert : AuditableAggregateRoot
{
    private OperationalAlert() { }

    public OperationalAlert(OperationalReading reading)
    {
        Guard.Against(!reading.Anomalous,
            Error.Validation("READING_NOT_ANOMALOUS", "An alert requires an anomalous reading."));
        Reading = reading;
        ReadingId = reading.Id;
        MachineId = reading.MachineId;
        Message = string.Create(CultureInfo.InvariantCulture,
            $"DEMO {reading.Metric}: {reading.Value} {reading.Unit} outside illustrative range [{reading.Minimum}, {reading.Maximum}].");
    }

    public long Id { get; private set; }
    public long ReadingId { get; private set; }
    public long MachineId { get; private set; }
    public string Message { get; private set; } = string.Empty;
    public string Status { get; private set; } = "OPEN";
    public string NotificationStatus { get; private set; } = "PENDING";
    public OperationalReading Reading { get; private set; } = null!;

    public void Acknowledge() => Status = "ACKNOWLEDGED";
    public void Delivered() => NotificationStatus = "DELIVERED";
}
