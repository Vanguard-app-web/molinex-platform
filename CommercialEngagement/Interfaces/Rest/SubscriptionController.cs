using Microsoft.AspNetCore.Mvc;
using Molinex.Platform.CommercialEngagement.Interfaces.Acl;
using Molinex.Platform.CommercialEngagement.Interfaces.Rest.Resources;
using Molinex.Platform.CommercialEngagement.Interfaces.Rest.Transform;
using Molinex.Platform.IdentityAndAccessManagement.Infrastructure.Pipeline.Middleware.Attributes;
namespace Molinex.Platform.CommercialEngagement.Interfaces.Rest;
[ApiController,Authorize,Route("api/v1/commercial/subscription"),Tags("Subscriptions")]
public class SubscriptionController(ISubscriptionAccessFacade facade):ControllerBase {
 [HttpGet,ProducesResponseType<SubscriptionResource>(200),ProducesResponseType<ProblemDetails>(401)]
 public async Task<IActionResult> Get(CancellationToken t,[FromHeader(Name="Accept-Language")]string? acceptLanguage=null){var u=(Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Aggregates.User)HttpContext.Items["User"]!;return Ok(CommercialResourceAssembler.ToResource(await facade.GetAccess(u.MillId,t)));}
}
