using Molinex.Platform.OperationalIntelligence.Application.QueryServices;
using Molinex.Platform.OperationalIntelligence.Domain.Model.Aggregates;
using Molinex.Platform.OperationalIntelligence.Domain.Repositories;

namespace Molinex.Platform.OperationalIntelligence.Application.Internal.QueryServices;

public class OperationalQueryService(IOperationalRepository repository) : IOperationalQueryService
{
    public Task<IReadOnlyList<OperationalReading>> Readings(CancellationToken cancellationToken) =>
        repository.Readings(cancellationToken);

    public Task<IReadOnlyList<OperationalAlert>> Alerts(CancellationToken cancellationToken) =>
        repository.Alerts(cancellationToken);
}
