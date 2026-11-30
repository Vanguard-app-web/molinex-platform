using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Aggregates;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Queries;

namespace Molinex.Platform.IdentityAndAccessManagement.Application.QueryServices;

public interface IUserQueryService
{
    Task<User?> Handle(GetUserByIdQuery query, CancellationToken cancellationToken);
    Task<IReadOnlyList<User>> Handle(GetUsersByMillQuery query, CancellationToken cancellationToken);
    Task<User?> Handle(GetUserByIdForMillQuery query, CancellationToken cancellationToken);
}
