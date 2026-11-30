namespace Molinex.Platform.AssetAndMaintenanceManagement.Interfaces.Acl;

/// <summary>Read-only boundary for contexts that need to validate a machine.</summary>
public interface IAssetContextFacade
{
    Task<bool> MachineExists(long id, CancellationToken cancellationToken);
}
