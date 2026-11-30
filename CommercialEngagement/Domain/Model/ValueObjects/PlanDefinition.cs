namespace Molinex.Platform.CommercialEngagement.Domain.Model.ValueObjects;

public sealed record PlanFeatureDefinition(string Code, string Label, bool Included);

public record PlanDefinition(
    string Id,
    string Name,
    string Description,
    decimal Amount,
    string Currency,
    PlanFeatureDefinition[] FeatureAvailability)
{
    public string PriceLabel => $"S/ {Amount:0.00} / mes";

    // Kept for clients released before the detailed availability contract.
    public string[] Features => FeatureAvailability.Where(feature => feature.Included)
        .Select(feature => feature.Label).ToArray();

    private static PlanFeatureDefinition[] Availability(int includedCount) =>
    [
        new("PRODUCTION", "Recepciones, lotes y procesos de producción", includedCount >= 1),
        new("TRACEABILITY", "Trazabilidad de materia prima por molino", includedCount >= 2),
        new("ACCESS_CONTROL", "Usuarios, roles y permisos", includedCount >= 3),
        new("QUALITY", "Control de calidad y rendimiento", includedCount >= 4),
        new("WASTE", "Seguimiento de merma e indicadores", includedCount >= 5),
        new("ASSETS", "Maquinaria y mantenimiento", includedCount >= 6),
        new("OPERATIONAL", "Lecturas y alertas operativas", includedCount >= 7),
        new("REPORTS", "Reportes avanzados y tendencias", includedCount >= 8),
        new("SUPPORT", "Soporte escalable para el equipo", includedCount >= 9)
    ];

    public static readonly PlanDefinition[] Catalog =
    [
        new("BASIC", "Básico",
            "Herramientas esenciales para molinos pequeños que comienzan su transformación digital.",
            99, "PEN", Availability(3)),
        new("PROFESSIONAL", "Profesional",
            "Mayor visibilidad y control para equipos en crecimiento.",
            199, "PEN", Availability(6)),
        new("ENTERPRISE", "Empresarial",
            "Una visión integral para operaciones complejas, varios equipos y decisiones basadas en datos.",
            349, "PEN", Availability(9))
    ];

    public static PlanDefinition? Find(string id) =>
        Catalog.FirstOrDefault(plan => plan.Id == id);
}
