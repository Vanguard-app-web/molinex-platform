using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Errors;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Events;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.ValueObjects;

namespace Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Aggregates;

public class User : AuditableAggregateRoot
{
    public const string AdministratorRole = "ADMINISTRATOR";
    public string FullName { get; private set; } = "Administrador Demo";
    public string JobTitle { get; private set; } = "";
    public string PhoneNumber { get; private set; } = "";
    public long MillId { get; private set; } = 1;
    public string Status => Active ? "ACTIVE" : "INACTIVE";
    public int TokenVersion { get; private set; }
    public void EndSessions() => TokenVersion++;
    public static readonly string[] Roles = ["ADMINISTRATOR", "PRODUCTION_OPERATOR", "MAINTENANCE_TECHNICIAN"];
    public static User Register(EmailAddress email, string hash, string fullName, string role, long millId)
    {
        Guard.Against(!Roles.Contains(role) || millId <= 0, IamErrors.InvalidUserData);
        var user = new User(email, hash, role) { MillId = millId };
        user.UpdateProfile(fullName, "", ""); return user;
    }
    public void UpdateProfile(string name, string job, string phone)
    {
        Guard.Against(string.IsNullOrWhiteSpace(name) || name.Length > 150 || job.Length > 100 || phone.Length > 30, IamErrors.InvalidUserData);
        var digits=System.Text.RegularExpressions.Regex.Replace(phone,"[^0-9]","");
        Guard.Against(phone.Length>0 && (!System.Text.RegularExpressions.Regex.IsMatch(phone,@"^\+?[0-9\s().-]+$") || digits.Length<7 || digits.Length>15),IamErrors.InvalidUserData);
        FullName=name.Trim(); JobTitle=job.Trim(); PhoneNumber=phone.Trim();
    }
    public void AssignRole(string role)
    {
        Guard.Against(!Roles.Contains(role), IamErrors.InvalidUserData); Role=role; TokenVersion++;
    }

    private User()
    {
        Email = null!;
        PasswordHash = string.Empty;
        Role = string.Empty;
    }

    private User(EmailAddress email, string passwordHash, string role)
    {
        Guard.Against(string.IsNullOrWhiteSpace(passwordHash), IamErrors.InvalidUserData);
        Email = email;
        PasswordHash = passwordHash;
        Role = role;
        Active = true;
        AddDomainEvent(() => new UserRegisteredEvent(Id, Role));
    }

    public UserId Id { get; private set; }
    public EmailAddress Email { get; private set; }

    /// <summary>BCrypt hash. The password itself is never stored.</summary>
    public string PasswordHash { get; private set; }

    public string Role { get; private set; }
    public bool Active { get; private set; }

    public static User RegisterAdministrator(EmailAddress email, string passwordHash) =>
        new(email, passwordHash, AdministratorRole);
}
