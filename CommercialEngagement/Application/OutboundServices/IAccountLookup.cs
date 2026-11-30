namespace Molinex.Platform.CommercialEngagement.Application.OutboundServices;

public interface IAccountLookup
{
    Task<bool> Exists(string email, CancellationToken cancellationToken);
}
