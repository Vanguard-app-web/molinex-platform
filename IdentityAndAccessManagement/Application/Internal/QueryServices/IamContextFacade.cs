using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.ValueObjects;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Repositories;
using Molinex.Platform.IdentityAndAccessManagement.Interfaces.Acl;

namespace Molinex.Platform.IdentityAndAccessManagement.Application.Internal.QueryServices;

public sealed class IamContextFacade(IUserRepository users) : IIamContextFacade
{
    public async Task<bool> AccountExists(string email, CancellationToken cancellationToken) =>
        await users.FindByEmailAsync(new EmailAddress(email), cancellationToken) is not null;
}
