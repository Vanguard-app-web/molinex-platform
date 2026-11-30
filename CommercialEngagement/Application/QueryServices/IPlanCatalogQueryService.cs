using Molinex.Platform.CommercialEngagement.Domain.Model.ValueObjects;
namespace Molinex.Platform.CommercialEngagement.Application.QueryServices;
public interface IPlanCatalogQueryService { IReadOnlyList<PlanDefinition> GetPlans(); }
