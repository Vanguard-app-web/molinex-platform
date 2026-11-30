using Molinex.Platform.OperationalIntelligence.Domain.Model.Aggregates;

namespace Molinex.Platform.OperationalIntelligence.Domain.Repositories;

public interface IOperationalRepository
{
    Task Add(OperationalReading reading, OperationalAlert? alert, CancellationToken cancellationToken);
    Task<IReadOnlyList<OperationalReading>> Readings(CancellationToken cancellationToken);
    Task<IReadOnlyList<OperationalAlert>> Alerts(CancellationToken cancellationToken);
    Task<OperationalAlert?> Alert(long id, CancellationToken cancellationToken);
}
