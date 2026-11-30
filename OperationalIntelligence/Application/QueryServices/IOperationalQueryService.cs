using Molinex.Platform.OperationalIntelligence.Domain.Model.Aggregates;

namespace Molinex.Platform.OperationalIntelligence.Application.QueryServices;

public interface IOperationalQueryService
{
    Task<IReadOnlyList<OperationalReading>> Readings(CancellationToken cancellationToken);
    Task<IReadOnlyList<OperationalAlert>> Alerts(CancellationToken cancellationToken);
}
