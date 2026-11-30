using Molinex.Platform.CommercialEngagement.Domain.Model.ValueObjects;
using Molinex.Platform.CommercialEngagement.Interfaces.Acl;
using Molinex.Platform.CommercialEngagement.Domain.Repositories;
namespace Molinex.Platform.CommercialEngagement.Application.Internal.OutboundServices;
public class PaidPurchaseFacade(IPlanPurchaseRepository purchases):IPaidPurchaseFacade {
 public async Task<string?> GetPurchaserEmail(Guid id,string token,CancellationToken t){var p=await purchases.Find(id,t);return p!=null&&p.Owns(token)&&p.State==PurchaseState.Paid&&p.ActiveUntil>DateTime.UtcNow?p.Email:null;}
 public async Task Claim(Guid id,string token,long millId,CancellationToken t){var p=await purchases.Find(id,t);if(p==null||!p.Owns(token)||p.State!=PurchaseState.Paid)throw new InvalidOperationException("Purchase cannot be claimed.");p.Claim(millId);}
}
