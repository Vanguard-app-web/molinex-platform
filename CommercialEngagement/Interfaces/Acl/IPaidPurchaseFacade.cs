namespace Molinex.Platform.CommercialEngagement.Interfaces.Acl;
public interface IPaidPurchaseFacade {
 Task<string?> GetPurchaserEmail(Guid id,string token,CancellationToken t);
 Task Claim(Guid id,string token,long millId,CancellationToken t);
}
