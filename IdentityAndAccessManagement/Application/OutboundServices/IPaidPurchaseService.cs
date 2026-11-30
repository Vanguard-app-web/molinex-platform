namespace Molinex.Platform.IdentityAndAccessManagement.Application.OutboundServices;
public interface IPaidPurchaseService {Task<string?> Email(Guid purchaseId,string token,CancellationToken t); Task Claim(Guid purchaseId,string token,long millId,CancellationToken t);}
