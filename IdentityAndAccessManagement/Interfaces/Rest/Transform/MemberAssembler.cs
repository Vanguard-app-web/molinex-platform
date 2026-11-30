using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Aggregates;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.ValueObjects;
using Molinex.Platform.IdentityAndAccessManagement.Interfaces.Rest.Resources;
namespace Molinex.Platform.IdentityAndAccessManagement.Interfaces.Rest.Transform;
public static class MemberAssembler {
 public static MemberResource ToResource(User u)=>new(u.Id.Value.ToString(),u.Email.Address,u.FullName,u.JobTitle,u.PhoneNumber,u.Role,RolePermissions.For(u.Role),u.Status,u.MillId);
}
