using Microsoft.AspNetCore.Mvc;
using Molinex.Platform.CommercialEngagement.Interfaces.Acl;
using Molinex.Platform.IdentityAndAccessManagement.Infrastructure.Pipeline.Middleware.Attributes;
namespace Molinex.Platform.CommercialEngagement.Interfaces.Rest;
[ApiController,Authorize,Route("api/v1/commercial/subscription"),Tags("Subscriptions")]
public class SubscriptionController(ISubscriptionAccessFacade facade):ControllerBase {
 [HttpGet,ProducesResponseType<SubscriptionAccess>(200),ProducesResponseType<ProblemDetails>(401)]
 public async Task<IActionResult> Get(CancellationToken t){var u=(Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Aggregates.User)HttpContext.Items["User"]!;return Ok(await facade.GetAccess(u.MillId,t));}
}
