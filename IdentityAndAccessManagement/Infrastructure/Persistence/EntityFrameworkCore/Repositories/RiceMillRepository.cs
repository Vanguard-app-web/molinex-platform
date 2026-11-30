using Microsoft.EntityFrameworkCore;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Aggregates;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Repositories;
using Molinex.Platform.Shared.Infrastructure.Persistence.EntityFrameworkCore.Configuration;

namespace Molinex.Platform.IdentityAndAccessManagement.Infrastructure.Persistence.EntityFrameworkCore.Repositories;

public sealed class RiceMillRepository(AppDbContext context) : IRiceMillRepository
{
    public async Task Add(RiceMill mill, CancellationToken cancellationToken) =>
        await context.Set<RiceMill>().AddAsync(mill, cancellationToken);

    public Task<RiceMill?> Find(long id, CancellationToken cancellationToken) =>
        context.Set<RiceMill>().FirstOrDefaultAsync(mill => mill.Id == id, cancellationToken);
}
