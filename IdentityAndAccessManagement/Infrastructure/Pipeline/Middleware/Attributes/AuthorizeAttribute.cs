using Microsoft.AspNetCore.Mvc.Filters;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Aggregates;
using Molinex.Platform.Shared.Interfaces.Rest.ProblemDetails;

namespace Molinex.Platform.IdentityAndAccessManagement.Infrastructure.Pipeline.Middleware.Attributes;

/// <summary>Requires a request authenticated by <c>RequestAuthorizationMiddleware</c>; otherwise answers 401.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class AuthorizeAttribute : Attribute, IAsyncAuthorizationFilter
{
    public const string UserItemKey = "User";

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        if (context.ActionDescriptor.EndpointMetadata.OfType<AllowAnonymousAttribute>().Any()) return;
        if (context.HttpContext.Items[UserItemKey] is User { Active: true } user) {
            var path=context.HttpContext.Request.Path.Value??"";
            if(path.Contains("/reports")&&user.Role!=User.AdministratorRole){context.Result=context.HttpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>().ToActionResult(context.HttpContext,Error.Forbidden("FORBIDDEN","Reports require administrator access."));return;}
            if(path.Contains("/operational-")&&!HttpMethods.IsGet(context.HttpContext.Request.Method)&&user.Role=="PRODUCTION_OPERATOR"){context.Result=context.HttpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>().ToActionResult(context.HttpContext,Error.Forbidden("FORBIDDEN","Only administrators and technicians manage readings and alerts."));return;}
            var feature=path.Contains("/reports")?"REPORTS":path.Contains("/operational-")?"OPERATIONAL":path.Contains("quality-")||path.Contains("waste-")||path.Contains("yield-")||path.Contains("rice-composition")?"QUALITY":path.Contains("machines")||path.Contains("maintenance-records")?"ASSETS":path.Contains("production-")||path.Contains("raw-material-")?"PRODUCTION":null;
            if(feature!=null){var subscription=await context.HttpContext.RequestServices.GetRequiredService<Molinex.Platform.CommercialEngagement.Interfaces.Acl.ISubscriptionAccessFacade>().GetAccess(user.MillId,context.HttpContext.RequestAborted);if(!subscription.Features.Contains(feature)){context.Result=context.HttpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>().ToActionResult(context.HttpContext,Error.Forbidden("PLAN_FEATURE_REQUIRED","Your mill needs an active plan that includes this feature."));return;}}
            var read=HttpMethods.IsGet(context.HttpContext.Request.Method);
            var production=path.Contains("production-") || path.Contains("raw-material-") || path.Contains("quality-") || path.Contains("waste-");
            var assets=path.Contains("machines") || path.Contains("maintenance-records");
            if(user.Role==User.AdministratorRole || read || (!production&&!assets) || (production&&user.Role=="PRODUCTION_OPERATOR") || (assets&&user.Role=="MAINTENANCE_TECHNICIAN")) return;
            context.Result=context.HttpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>().ToActionResult(context.HttpContext,Error.Forbidden("FORBIDDEN","Your role cannot perform this operation."));return;
        }
        var problemDetailsFactory = context.HttpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>();
        context.HttpContext.Response.Headers.WWWAuthenticate = "Bearer";
        context.Result = problemDetailsFactory.ToActionResult(context.HttpContext, SharedErrors.Unauthorized);
    }
}
