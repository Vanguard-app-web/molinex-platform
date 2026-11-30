using Molinex.Platform.IdentityAndAccessManagement.Application.Internal.OutboundServices;
using Molinex.Platform.IdentityAndAccessManagement.Application.QueryServices;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Queries;
using Molinex.Platform.IdentityAndAccessManagement.Infrastructure.Pipeline.Middleware.Attributes;
using Molinex.Platform.Shared.Application.Context;

namespace Molinex.Platform.IdentityAndAccessManagement.Infrastructure.Pipeline.Middleware.Components;

/// <summary>Validates the Bearer token, when present, and attaches the signed-in user to the request.</summary>
public class RequestAuthorizationMiddleware(RequestDelegate next)
{
    private const string BearerPrefix = "Bearer ";

    public async Task InvokeAsync(HttpContext context, IUserQueryService userQueryService, ITokenService tokenService,
        ICurrentMillContextAccessor currentMill)
    {
        currentMill.Clear();
        var header = context.Request.Headers.Authorization.FirstOrDefault();
        if (header is not null && header.StartsWith(BearerPrefix, StringComparison.OrdinalIgnoreCase))
        {
            var userId = await tokenService.ValidateToken(header[BearerPrefix.Length..].Trim());
            if (userId.HasValue) {
                var user=await userQueryService.Handle(new GetUserByIdQuery(userId.Value),context.RequestAborted);
                var jwt=new Microsoft.IdentityModel.JsonWebTokens.JsonWebToken(header[BearerPrefix.Length..].Trim());
                if (user is { Active: true } &&
                    jwt.Claims.FirstOrDefault(claim => claim.Type == "ver")?.Value ==
                    user.TokenVersion.ToString(System.Globalization.CultureInfo.InvariantCulture))
                {
                    context.Items[AuthorizeAttribute.UserItemKey] = user;
                    currentMill.Set(user.MillId);
                }
            }
        }

        await next(context);
    }
}
