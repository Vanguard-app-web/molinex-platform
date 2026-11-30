using Molinex.Platform.CommercialEngagement.Interfaces.Acl;
using Molinex.Platform.IdentityAndAccessManagement.Application.OutboundServices;
namespace Molinex.Platform.IdentityAndAccessManagement.Application.Internal.OutboundServices;
public class PaidPurchaseService(IPaidPurchaseFacade facade):IPaidPurchaseService {
 public Task<string?> Email(Guid id,string token,CancellationToken t)=>facade.GetPurchaserEmail(id,token,t);
 public Task Claim(Guid id,string token,long mill,CancellationToken t)=>facade.Claim(id,token,mill,t);
}
