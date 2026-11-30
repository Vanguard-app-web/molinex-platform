using Microsoft.AspNetCore.Mvc;
using Molinex.Platform.CommercialEngagement.Application.QueryServices;
using Molinex.Platform.CommercialEngagement.Interfaces.Rest.Resources;
using Molinex.Platform.CommercialEngagement.Interfaces.Rest.Transform;

namespace Molinex.Platform.CommercialEngagement.Interfaces.Rest;

[ApiController, Route("api/v1/commercial"), Tags("Commercial Engagement")]
public class PlanCatalogController(IPlanCatalogQueryService plans) : ControllerBase
{
    [HttpGet("plans")]
    [ProducesResponseType<PlanResource[]>(StatusCodes.Status200OK)]
    public IActionResult Plans([FromHeader(Name = "Accept-Language")] string? acceptLanguage = null) =>
        Ok(plans.GetPlans().Select(CommercialResourceAssembler.ToResource));

    [HttpGet("value-proposition")]
    [ProducesResponseType<ValuePropositionResource>(StatusCodes.Status200OK)]
    public IActionResult Proposition([FromHeader(Name = "Accept-Language")] string? acceptLanguage = null) =>
        Ok(new ValuePropositionResource("Tu molino, conectado y bajo control",
        [
            "Sigue cada recepción y lote hasta su producción.",
            "Controla la calidad y reduce las pérdidas.",
            "Organiza el mantenimiento y detecta anomalías.",
            "Consulta información de tu molino con permisos por rol."
        ]));
}
