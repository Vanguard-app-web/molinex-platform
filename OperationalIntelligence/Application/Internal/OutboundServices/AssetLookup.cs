using Molinex.Platform.AssetAndMaintenanceManagement.Interfaces.Acl;
using Molinex.Platform.OperationalIntelligence.Application.OutboundServices;

namespace Molinex.Platform.OperationalIntelligence.Application.Internal.OutboundServices;

/// <summary>Operations reads Assets through its published boundary, never its tables.</summary>
public class AssetLookup(IAssetContextFacade facade) : IAssetLookup
{
    public Task<bool> Exists(long id, CancellationToken cancellationToken) =>
        facade.MachineExists(id, cancellationToken);
}
