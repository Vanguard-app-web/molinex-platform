using Microsoft.EntityFrameworkCore;
using Molinex.Platform.OperationalIntelligence.Domain.Model.Aggregates;
using Molinex.Platform.OperationalIntelligence.Domain.Repositories;
using Molinex.Platform.Shared.Infrastructure.Persistence.EntityFrameworkCore.Configuration;

namespace Molinex.Platform.OperationalIntelligence.Infrastructure.Persistence;

public class OperationalRepository(AppDbContext db) : IOperationalRepository
{
    private void RequireTenantConfiguration()
    {
        foreach (var type in new[] { typeof(OperationalReading), typeof(OperationalAlert) })
        {
            var entity = db.Model.FindEntityType(type);
            if (entity?.FindProperty("MillId") is null || !entity.GetDeclaredQueryFilters().Any())
                throw new InvalidOperationException(
                    "Operational Intelligence requires the shared MillId mappings and tenant query filters before use.");
        }
    }

    public async Task Add(OperationalReading reading, OperationalAlert? alert, CancellationToken cancellationToken)
    {
        RequireTenantConfiguration();
        await db.AddAsync(reading, cancellationToken);
        if (alert is not null) await db.AddAsync(alert, cancellationToken);
    }

    public async Task<IReadOnlyList<OperationalReading>> Readings(CancellationToken cancellationToken)
    {
        RequireTenantConfiguration();
        return await db.Set<OperationalReading>().AsNoTracking()
            .OrderByDescending(reading => reading.RecordedAt).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OperationalAlert>> Alerts(CancellationToken cancellationToken)
    {
        RequireTenantConfiguration();
        return await db.Set<OperationalAlert>().AsNoTracking()
            .OrderByDescending(alert => alert.Id).ToListAsync(cancellationToken);
    }

    public Task<OperationalAlert?> Alert(long id, CancellationToken cancellationToken)
    {
        RequireTenantConfiguration();
        // Keep tracking enabled so acknowledgement is saved by the existing unit of work.
        return db.Set<OperationalAlert>().FirstOrDefaultAsync(alert => alert.Id == id, cancellationToken);
    }
}
