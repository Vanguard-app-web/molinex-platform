namespace Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Queries;

public sealed record GetUsersByMillQuery(long MillId);

public sealed record GetUserByIdForMillQuery(long UserId, long MillId);
