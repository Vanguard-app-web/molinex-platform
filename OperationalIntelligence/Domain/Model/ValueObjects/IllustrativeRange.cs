namespace Molinex.Platform.OperationalIntelligence.Domain.Model.ValueObjects;

/// <summary>Demo thresholds only. These are not manufacturer operating limits.</summary>
public sealed record IllustrativeRange
{
    public IllustrativeRange(decimal minimum, decimal maximum)
    {
        Guard.Against(minimum >= maximum,
            Error.Validation("INVALID_RANGE", "Minimum must be less than maximum."));
        Minimum = minimum;
        Maximum = maximum;
    }

    public decimal Minimum { get; }
    public decimal Maximum { get; }
    public bool Contains(decimal value) => value >= Minimum && value <= Maximum;
}
