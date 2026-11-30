namespace Molinex.Platform.IdentityAndAccessManagement.Domain.Model.ValueObjects;
public static class RolePermissions
{
 public static string[] For(string role) => role switch {
 "ADMINISTRATOR" => ["MANAGE_USERS","MANAGE_PRODUCTION","MANAGE_MAINTENANCE","VIEW_OPERATIONAL_INFORMATION","VIEW_REPORTS"],
 "PRODUCTION_OPERATOR" => ["MANAGE_PRODUCTION","VIEW_OPERATIONAL_INFORMATION"],
 "MAINTENANCE_TECHNICIAN" => ["MANAGE_MAINTENANCE","VIEW_OPERATIONAL_INFORMATION"], _ => [] };
}
