using Microsoft.EntityFrameworkCore;
using Molinex.Platform.ReportingAndAnalytics.Domain.Model.Aggregates;
using Molinex.Platform.ReportingAndAnalytics.Domain.Repositories;
using Molinex.Platform.Shared.Infrastructure.Persistence.EntityFrameworkCore.Configuration;

namespace Molinex.Platform.ReportingAndAnalytics.Infrastructure.Persistence;

public class ReportRepository(AppDbContext context) : IReportRepository
{
    public async Task Add(GeneratedReport report, CancellationToken cancellationToken)
    {
        await context.Set<GeneratedReport>().AddAsync(report, cancellationToken);
    }

    public async Task<IReadOnlyList<GeneratedReport>> List(CancellationToken cancellationToken)
    {
        return await context.Set<GeneratedReport>()
            .AsNoTracking()
            .OrderByDescending(report => report.CreatedAt)
            .ThenByDescending(report => report.Id)
            .ToListAsync(cancellationToken);
    }
}
