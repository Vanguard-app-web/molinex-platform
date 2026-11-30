namespace Molinex.Platform.CommercialEngagement.Domain.Model.ValueObjects;
public record PlanDefinition(string Id,string Name,decimal Amount,string Currency,string[] Features) {
 public string PriceLabel=>$"S/ {Amount:0.00} / mes";
 public static readonly PlanDefinition[] Catalog=[
 new("BASIC","Básico",99,"PEN",["Recepciones, lotes y producción","Trazabilidad por molino","Usuarios con permisos"]),
 new("PROFESSIONAL","Profesional",199,"PEN",["Todo el plan Básico","Calidad y merma","Máquinas y mantenimiento"]),
 new("ENTERPRISE","Enterprise",349,"PEN",["Todo el plan Profesional","Lecturas y alertas operativas","Reportes y tendencias"])];
 public static PlanDefinition? Find(string id)=>Catalog.FirstOrDefault(p=>p.Id==id);
}
