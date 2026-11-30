using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Aggregates;
namespace Molinex.Platform.IdentityAndAccessManagement.Domain.Repositories;
public interface IRiceMillRepository { Task Add(RiceMill mill,CancellationToken t);Task<RiceMill?> Find(long id,CancellationToken t); }
