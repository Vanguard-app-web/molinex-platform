using Molinex.Platform.AssetAndMaintenanceManagement.Domain.Repositories;
using Molinex.Platform.AssetAndMaintenanceManagement.Interfaces.Acl;

namespace Molinex.Platform.AssetAndMaintenanceManagement.Application.Internal.QueryServices;

public class AssetContextFacade(IMachineRepository machines) : IAssetContextFacade
{
    public Task<bool> MachineExists(long id, CancellationToken cancellationToken) =>
        id > 0 ? machines.ExistsByIdAsync(id, cancellationToken) : Task.FromResult(false);
}
