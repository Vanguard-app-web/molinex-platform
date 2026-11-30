namespace Molinex.Platform.OperationalIntelligence.Domain.Model.Events;

public record OperationalReadingRecordedEvent(long ReadingId, long MachineId, bool Anomalous) : IEvent;
