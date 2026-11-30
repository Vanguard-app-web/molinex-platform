using Molinex.Platform.CommercialEngagement.Application.OutboundServices;
using Molinex.Platform.IdentityAndAccessManagement.Interfaces.Acl;

namespace Molinex.Platform.CommercialEngagement.Application.Internal.OutboundServices;

public sealed class IamAccountLookup(IIamContextFacade iam) : IAccountLookup
{
    public Task<bool> Exists(string email, CancellationToken cancellationToken) =>
        iam.AccountExists(email, cancellationToken);
}
