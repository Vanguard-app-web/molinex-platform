using Microsoft.AspNetCore.OpenApi;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi;

namespace Molinex.Platform.Shared.Infrastructure.Interfaces.AspNetCore.OpenApi;

/// <summary>Adds the shared RFC 7807 response contract without replacing endpoint-specific responses.</summary>
public sealed class ApiResponsesTransformer : IOpenApiOperationTransformer
{
    private static readonly string[] ErrorStatuses = ["400", "401", "403", "404", "409", "500"];

    public async Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        operation.Responses ??= new OpenApiResponses();
        var problemSchema = await context.GetOrCreateSchemaAsync(
            typeof(ProblemDetails), null, cancellationToken);

        foreach (var status in ErrorStatuses)
        {
            if (operation.Responses.ContainsKey(status)) continue;
            operation.Responses[status] = new OpenApiResponse
            {
                Description = status == "500" ? "Unexpected server error" : "Request error",
                Content = new Dictionary<string, OpenApiMediaType>
                {
                    ["application/problem+json"] = new() { Schema = problemSchema }
                }
            };
        }
    }
}
