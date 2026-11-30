using Molinex.Platform.CommercialEngagement.Interfaces.Acl;
using Molinex.Platform.CommercialEngagement.Domain.Repositories;
namespace Molinex.Platform.CommercialEngagement.Application.Internal.QueryServices;
public class SubscriptionAccessFacade(IPlanPurchaseRepository purchases):ISubscriptionAccessFacade {
 public async Task<SubscriptionAccess> GetAccess(long mill,CancellationToken t){var p=await purchases.Active(mill,t);if(p==null)return new("INACTIVE",null,null,[]);var features=p.PlanCode switch{"BASIC"=>new[]{"PRODUCTION"},"PROFESSIONAL"=>new[]{"PRODUCTION","QUALITY","ASSETS"},_=>new[]{"PRODUCTION","QUALITY","ASSETS","OPERATIONAL","REPORTS"}};return new("ACTIVE",p.PlanCode,p.ActiveUntil,features);}
}
