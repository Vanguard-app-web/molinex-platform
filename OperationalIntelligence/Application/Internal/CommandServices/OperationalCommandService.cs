using Cortex.Mediator.Commands;
using Molinex.Platform.OperationalIntelligence.Application.CommandServices;
using Molinex.Platform.OperationalIntelligence.Application.OutboundServices;
using Molinex.Platform.OperationalIntelligence.Domain.Model.Aggregates;
using Molinex.Platform.OperationalIntelligence.Domain.Model.Commands;
using Molinex.Platform.OperationalIntelligence.Domain.Model.ValueObjects;
using Molinex.Platform.OperationalIntelligence.Domain.Repositories;

namespace Molinex.Platform.OperationalIntelligence.Application.Internal.CommandServices;

public class OperationalCommandService(IOperationalRepository repository, IAssetLookup assets,
    IConfiguration configuration) : IOperationalCommandService,
    ICommandHandler<RecordOperationalReadingCommand, Result<OperationalReading>>,
    ICommandHandler<AcknowledgeAlertCommand, Result<OperationalAlert>>
{
    public async Task<Result<OperationalReading>> Handle(RecordOperationalReadingCommand command,
        CancellationToken cancellationToken)
    {
        if (!await assets.Exists(command.MachineId, cancellationToken))
            return Result<OperationalReading>.Failure(Error.NotFound("MACHINE_NOT_FOUND", "Machine not found in this mill."));

        try
        {
            var section = configuration.GetSection($"DemoThresholds:{command.Metric}");
            var minimum = section.GetValue<decimal?>("Minimum");
            var maximum = section.GetValue<decimal?>("Maximum");
            if (minimum is null || maximum is null)
                return Result<OperationalReading>.Failure(Error.Validation("THRESHOLDS_NOT_CONFIGURED",
                    "Illustrative thresholds must be configured first."));

            var reading = new OperationalReading(command.MachineId, command.Metric, command.Unit,
                command.Value, command.RecordedAt, new IllustrativeRange(minimum.Value, maximum.Value));
            var alert = reading.Anomalous ? new OperationalAlert(reading) : null;
            await repository.Add(reading, alert, cancellationToken);
            return Result<OperationalReading>.Success(reading);
        }
        catch (DomainRuleException exception)
        {
            return Result<OperationalReading>.Failure(exception.Error);
        }
    }

    public async Task<Result<OperationalAlert>> Handle(AcknowledgeAlertCommand command,
        CancellationToken cancellationToken)
    {
        var alert = await repository.Alert(command.Id, cancellationToken);
        if (alert is null)
            return Result<OperationalAlert>.Failure(Error.NotFound("ALERT_NOT_FOUND", "Alert not found."));
        alert.Acknowledge();
        return Result<OperationalAlert>.Success(alert);
    }
}
