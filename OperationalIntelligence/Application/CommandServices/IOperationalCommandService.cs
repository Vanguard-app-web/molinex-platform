using Molinex.Platform.OperationalIntelligence.Domain.Model.Aggregates;
using Molinex.Platform.OperationalIntelligence.Domain.Model.Commands;

namespace Molinex.Platform.OperationalIntelligence.Application.CommandServices;

public interface IOperationalCommandService
{
    Task<Result<OperationalReading>> Handle(RecordOperationalReadingCommand command, CancellationToken cancellationToken);
    Task<Result<OperationalAlert>> Handle(AcknowledgeAlertCommand command, CancellationToken cancellationToken);
}
