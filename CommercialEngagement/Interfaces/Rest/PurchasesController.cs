using Molinex.Platform.CommercialEngagement.Domain.Model.ValueObjects;
using Microsoft.AspNetCore.Mvc;
using Cortex.Mediator;
using Molinex.Platform.CommercialEngagement.Domain.Model.Commands;
using Molinex.Platform.CommercialEngagement.Application.QueryServices;
using Molinex.Platform.CommercialEngagement.Interfaces.Rest.Resources;
using Molinex.Platform.CommercialEngagement.Interfaces.Rest.Transform;
using Factory=Molinex.Platform.Shared.Interfaces.Rest.ProblemDetails.ProblemDetailsFactory;
namespace Molinex.Platform.CommercialEngagement.Interfaces.Rest;
[ApiController,Route("api/v1/commercial/purchases"),Tags("Plan purchases")]
public class PurchasesController(IMediator mediator,IPlanPurchaseQueryService purchases,Factory errors):ControllerBase {
 [HttpPost,ProducesResponseType<StartedPurchaseResource>(201),ProducesResponseType<ProblemDetails>(400),ProducesResponseType<ProblemDetails>(409),ProducesResponseType<ProblemDetails>(503)]
 public async Task<IActionResult> Start(StartPurchaseResource r,CancellationToken t,[FromHeader(Name="Accept-Language")]string? acceptLanguage=null){var user=HttpContext.Items["User"] as Molinex.Platform.IdentityAndAccessManagement.Domain.Model.Aggregates.User;if(user!=null&&user.Role!="ADMINISTRATOR")return errors.ToActionResult(this,Error.Forbidden("FORBIDDEN","Only administrators buy plans."));try{var result=await mediator.SendCommandAsync<StartPlanPurchaseCommand,Result<StartedPurchase>>(new(user?.Email.Address??r.Email,r.Plan,user?.MillId),t);return result.Match<IActionResult>(v=>StatusCode(201,CommercialResourceAssembler.ToResource(v)),e=>errors.ToActionResult(this,e));}catch(InvalidOperationException){return StatusCode(503,new ProblemDetails{Status=503,Title="Stripe sandbox is not configured or unavailable."});}}
 [HttpGet("{id:guid}"),ProducesResponseType<PurchaseStatusResource>(200),ProducesResponseType<ProblemDetails>(404)]
 public async Task<IActionResult> Status(Guid id,[FromHeader(Name="X-Purchase-Token")]string token,CancellationToken t,[FromHeader(Name="Accept-Language")]string? acceptLanguage=null){var p=await purchases.FindRecoverable(id,token,t);if(p==null)return NotFound();return Ok(CommercialResourceAssembler.ToResource(p));}
}
