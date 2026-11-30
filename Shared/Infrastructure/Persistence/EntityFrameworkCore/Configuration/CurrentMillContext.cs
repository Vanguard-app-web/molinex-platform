using Molinex.Platform.Shared.Application.Context;

namespace Molinex.Platform.Shared.Infrastructure.Persistence.EntityFrameworkCore.Configuration;

public sealed class CurrentMillContext : ICurrentMillContextAccessor
{
    public long? MillId { get; private set; }

    public void Set(long millId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(millId);
        MillId = millId;
    }

    public void Clear() => MillId = null;
}
