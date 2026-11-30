using Microsoft.EntityFrameworkCore;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Aggregates;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.ValueObjects;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Repositories;
using Molinex.Platform.Shared.Infrastructure.Persistence.EntityFrameworkCore.Configuration;
using Molinex.Platform.Shared.Infrastructure.Persistence.EntityFrameworkCore.Repositories;

namespace Molinex.Platform.IdentityAndAccessManagement.Infrastructure.Persistence.EntityFrameworkCore.Repositories;

public class UserRepository(AppDbContext context) : BaseRepository<User>(context), IUserRepository
{
    public async Task<User?> FindByEmailAsync(EmailAddress email, CancellationToken cancellationToken = default)
    {
        return await Context.Set<User>().FirstOrDefaultAsync(user => user.Email == email,
            cancellationToken);
    }

    public async Task<IReadOnlyList<User>> ListAsync(CancellationToken cancellationToken = default) =>
        await Context.Set<User>().OrderBy(user => user.Id).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<User>> ListByMillAsNoTrackingAsync(long millId,
        CancellationToken cancellationToken = default) =>
        await Context.Set<User>().AsNoTracking()
            .Where(user => user.MillId == millId)
            .OrderBy(user => user.Id)
            .ToListAsync(cancellationToken);

    public Task<User?> FindByIdAndMillAsNoTrackingAsync(long id, long millId,
        CancellationToken cancellationToken = default) =>
        Context.Set<User>().AsNoTracking()
            .FirstOrDefaultAsync(user => user.Id == new UserId(id) && user.MillId == millId,
                cancellationToken);

    public async Task<bool> AnyAsync(CancellationToken cancellationToken = default)
    {
        return await Context.Set<User>().AsNoTracking().AnyAsync(cancellationToken);
    }
}
