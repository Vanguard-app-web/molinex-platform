using Molinex.Platform.CommercialEngagement.Domain.Model.ValueObjects;
using Molinex.Platform.CommercialEngagement.Application.QueryServices;
namespace Molinex.Platform.CommercialEngagement.Application.Internal.QueryServices;
public class PlanCatalogQueryService:IPlanCatalogQueryService {public IReadOnlyList<PlanDefinition> GetPlans()=>PlanDefinition.Catalog;}
