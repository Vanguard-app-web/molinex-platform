using Molinex.Platform.OperationalIntelligence.Domain.Model.Events;
using Molinex.Platform.OperationalIntelligence.Domain.Model.ValueObjects;

namespace Molinex.Platform.OperationalIntelligence.Domain.Model.Aggregates;

public class OperationalReading : AuditableAggregateRoot
{
    private OperationalReading() { }

    public OperationalReading(long machineId, string metric, string unit, decimal value,
        DateTime recordedAt, IllustrativeRange range)
    {
        Guard.Against(machineId <= 0 || metric is not ("TEMPERATURE" or "VIBRATION" or "CURRENT"),
            Error.Validation("INVALID_READING", "Choose a supported metric and machine."));
        var expectedUnit = metric switch
        {
            "TEMPERATURE" => "CELSIUS",
            "VIBRATION" => "MM_PER_SECOND",
            _ => "AMPERE"
        };
        Guard.Against(unit != expectedUnit, Error.Validation("INVALID_UNIT", "Unit does not match metric."));
        RecordedAt = Guard.UtcInstant(recordedAt,
            Error.Validation("INVALID_READING_DATE", "Invalid reading date."));
        Guard.Against(RecordedAt > DateTime.UtcNow.AddMinutes(5),
            Error.Validation("INVALID_READING_DATE", "Readings cannot be in the future."));
        MachineId = machineId;
        Metric = metric;
        Unit = unit;
        Value = value;
        Minimum = range.Minimum;
        Maximum = range.Maximum;
        Anomalous = !range.Contains(value);
        AddDomainEvent(() => new OperationalReadingRecordedEvent(Id, MachineId, Anomalous));
    }

    public long Id { get; private set; }
    public long MachineId { get; private set; }
    public string Metric { get; private set; } = string.Empty;
    public string Unit { get; private set; } = string.Empty;
    public decimal Value { get; private set; }
    public DateTime RecordedAt { get; private set; }
    public bool Anomalous { get; private set; }
    public decimal Minimum { get; private set; }
    public decimal Maximum { get; private set; }
}
