using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Molinex.Platform.IdentityAndAccessManagement.Infrastructure.Pipeline.Middleware.Attributes;

namespace Molinex.Platform.Shared.Infrastructure.Interfaces.AspNetCore.OpenApi;

/// <summary>Overrides the document-level Bearer requirement for endpoints that are public.</summary>
public sealed class PublicEndpointSecurityTransformer : IOpenApiOperationTransformer
{
    public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        var metadata = context.Description.ActionDescriptor.EndpointMetadata;
        var allowsAnonymous = metadata.OfType<AllowAnonymousAttribute>().Any();
        var requiresAuthorization = metadata.OfType<AuthorizeAttribute>().Any();
        if (allowsAnonymous || !requiresAuthorization) operation.Security = [];
        return Task.CompletedTask;
    }
}
