namespace Molinex.Platform.CommercialEngagement.Interfaces.Acl;
public record SubscriptionAccess(string State,string? PlanCode,DateTime? ActiveUntil,string[] Features);
public interface ISubscriptionAccessFacade {Task<SubscriptionAccess> GetAccess(long millId,CancellationToken t);}
