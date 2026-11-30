using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Aggregates;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.ValueObjects;

namespace Molinex.Platform.IdentityAndAccessManagement.Domain.Repositories;

public interface IUserRepository : IBaseRepository<User>
{
    Task<User?> FindByEmailAsync(EmailAddress email, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<User>> ListAsync(CancellationToken cancellationToken = default);
    async Task<IReadOnlyList<User>> ListByMillAsNoTrackingAsync(long millId,
        CancellationToken cancellationToken = default) =>
        (await ListAsync(cancellationToken)).Where(user => user.MillId == millId).ToList();

    async Task<User?> FindByIdAndMillAsNoTrackingAsync(long id, long millId,
        CancellationToken cancellationToken = default)
    {
        var user = await FindByIdAsNoTrackingAsync(id, cancellationToken);
        return user?.MillId == millId ? user : null;
    }
    Task<bool> AnyAsync(CancellationToken cancellationToken = default);
}
