using Microsoft.AspNetCore.Mvc;
using Molinex.Platform.CommercialEngagement.Application.QueryServices;
namespace Molinex.Platform.CommercialEngagement.Interfaces.Rest;
[ApiController,Route("api/v1/commercial"),Tags("Commercial Engagement")]
public class PlanCatalogController(IPlanCatalogQueryService plans):ControllerBase {
 [HttpGet("plans"),ProducesResponseType(200)] public IActionResult Plans()=>Ok(plans.GetPlans().Select(p=>new {p.Id,p.Name,p.PriceLabel,p.Amount,p.Currency,billingPeriod="MONTHLY",p.Features}));
 [HttpGet("value-proposition"),ProducesResponseType(200)] public IActionResult Proposition()=>Ok(new {headline="Tu molino, conectado y bajo control",benefits=new[]{"Sigue cada recepción y lote hasta su producción.","Controla la calidad y reduce las pérdidas.","Organiza el mantenimiento y detecta anomalías.","Consulta información de tu molino con permisos por rol."}});
}
