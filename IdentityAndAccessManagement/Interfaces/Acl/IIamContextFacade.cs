namespace Molinex.Platform.IdentityAndAccessManagement.Interfaces.Acl;

/// <summary>Capabilities IAM exposes to other bounded contexts using primitive contracts only.</summary>
public interface IIamContextFacade
{
    Task<bool> AccountExists(string email, CancellationToken cancellationToken);
}
