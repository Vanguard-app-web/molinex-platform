using Cortex.Mediator.Commands;
using Molinex.Platform.OperationalIntelligence.Domain.Model.Aggregates;

namespace Molinex.Platform.OperationalIntelligence.Domain.Model.Commands;

public record RecordOperationalReadingCommand(long MachineId, string Metric, string Unit, decimal Value,
    DateTime RecordedAt) : ICommand<Result<OperationalReading>>;

public record AcknowledgeAlertCommand(long Id) : ICommand<Result<OperationalAlert>>;
