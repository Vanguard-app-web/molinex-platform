using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Molinex.Platform.Shared.Infrastructure.Interfaces.AspNetCore.OpenApi;

/// <summary>Documents CLR Int64 values as JSON integers while preserving nullable fields.</summary>
public sealed class Int64SchemaTransformer : IOpenApiSchemaTransformer
{
    public Task TransformAsync(
        OpenApiSchema schema,
        OpenApiSchemaTransformerContext context,
        CancellationToken cancellationToken)
    {
        var underlyingType = Nullable.GetUnderlyingType(context.JsonTypeInfo.Type);
        if (context.JsonTypeInfo.Type != typeof(long) && underlyingType != typeof(long))
            return Task.CompletedTask;

        schema.Type = JsonSchemaType.Integer;
        if (underlyingType == typeof(long)) schema.Type |= JsonSchemaType.Null;
        schema.Format = "int64";
        schema.Pattern = null;
        return Task.CompletedTask;
    }
}
