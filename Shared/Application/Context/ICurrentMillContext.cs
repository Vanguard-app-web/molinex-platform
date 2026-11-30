namespace Molinex.Platform.Shared.Application.Context;

/// <summary>Provides the mill selected by the authenticated request or trusted background scope.</summary>
public interface ICurrentMillContext
{
    long? MillId { get; }
}

/// <summary>Sets the current mill after authentication or inside trusted infrastructure.</summary>
public interface ICurrentMillContextAccessor : ICurrentMillContext
{
    void Set(long millId);
    void Clear();
}
