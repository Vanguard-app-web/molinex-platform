using Microsoft.AspNetCore.Mvc.Filters;
using Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Aggregates;
using Molinex.Platform.IdentityAndAccessManagement.Infrastructure.Pipeline.Middleware.Attributes;
using Molinex.Platform.Shared.Interfaces.Rest.ProblemDetails;

namespace Molinex.Platform.ReportingAndAnalytics.Interfaces.Rest;

[AttributeUsage(AttributeTargets.Class)]
internal sealed class ReportAdministratorAttribute : Attribute, IAuthorizationFilter
{
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        if (context.HttpContext.Items[AuthorizeAttribute.UserItemKey] is not User { Active: true } user ||
            user.Role == User.AdministratorRole)
            return;

        var errors = context.HttpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>();
        context.Result = errors.ToActionResult(
            context.HttpContext, Error.Forbidden("REPORT_ADMIN_REQUIRED", "Only administrators can access reports."));
    }
}
