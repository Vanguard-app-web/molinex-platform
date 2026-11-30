namespace Molinex.Platform.OperationalIntelligence.Application.OutboundServices;

public interface IAssetLookup
{
    Task<bool> Exists(long id, CancellationToken cancellationToken);
}
