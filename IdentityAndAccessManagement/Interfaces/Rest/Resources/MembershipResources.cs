using System.ComponentModel.DataAnnotations;
namespace Molinex.Platform.IdentityAndAccessManagement.Interfaces.Rest.Resources;
public record RegisterMemberResource([Required,EmailAddress]string Email,[Required,MinLength(12),MaxLength(72)]string Password,[Required,MaxLength(150)]string FullName,string Role="PRODUCTION_OPERATOR",string JobTitle="",string PhoneNumber="");
public record UpdateProfileResource([Required,MaxLength(150)]string FullName,string JobTitle="",string PhoneNumber="");
public record AssignRoleResource([Required]string Role);
public record MemberResource(string Id,string Email,string FullName,string JobTitle,string PhoneNumber,string Role,string[] Permissions,string Status,long MillId);
public record SessionResource(string UserId,string Token,string Email,string Role,string[] Permissions,long MillId);
