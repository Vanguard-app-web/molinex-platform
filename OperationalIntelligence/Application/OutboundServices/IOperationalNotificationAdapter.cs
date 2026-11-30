namespace Molinex.Platform.OperationalIntelligence.Application.OutboundServices;

public interface IOperationalNotificationAdapter
{
    Task<bool> Send(long id, long millId, string message, CancellationToken cancellationToken);
}
