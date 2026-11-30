using Microsoft.EntityFrameworkCore;
using Molinex.Platform.AssetAndMaintenanceManagement.Infrastructure.Persistence.EntityFrameworkCore.Configuration.Extensions;
using Molinex.Platform.CommercialEngagement.Infrastructure.Persistence.EntityFrameworkCore.Configuration.Extensions;
using Molinex.Platform.IdentityAndAccessManagement.Infrastructure.Persistence.EntityFrameworkCore.Configuration.Extensions;
using Molinex.Platform.OperationalIntelligence.Domain.Model.Aggregates;
using Molinex.Platform.OperationalIntelligence.Infrastructure.Persistence.EntityFrameworkCore.Configuration.Extensions;
using Molinex.Platform.ProductionManagement.Infrastructure.Persistence.EntityFrameworkCore.Configuration.Extensions;
using Molinex.Platform.QualityAndYieldControl.Infrastructure.Persistence.EntityFrameworkCore.Configuration.Extensions;
using Molinex.Platform.ReportingAndAnalytics.Domain.Model.Aggregates;
using Molinex.Platform.ReportingAndAnalytics.Infrastructure.Persistence.EntityFrameworkCore.Configuration.Extensions;
using Molinex.Platform.Shared.Application.Context;
using Molinex.Platform.Shared.Infrastructure.Persistence.EntityFrameworkCore.Configuration.Extensions;
using Molinex.Platform.Shared.Infrastructure.Persistence.EntityFrameworkCore.Interceptors;

namespace Molinex.Platform.Shared.Infrastructure.Persistence.EntityFrameworkCore.Configuration;

/// <summary>Single database context of the modular monolith. Each bounded context owns its mappings.</summary>
public class AppDbContext(
    DbContextOptions<AppDbContext> options,
    ICurrentMillContext? currentMill = null) : DbContext(options)
{
    private long CurrentMillId => currentMill?.MillId ?? 0;

    protected override void OnConfiguring(DbContextOptionsBuilder builder)
    {
        builder.AddInterceptors(new AuditableEntityInterceptor());
        base.OnConfiguring(builder);
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplySharedConfiguration();
        builder.ApplyProductionManagementConfiguration();
        builder.ApplyQualityAndYieldControlConfiguration();
        builder.ApplyAssetAndMaintenanceConfiguration();
        builder.ApplyIdentityAndAccessConfiguration();
        builder.ApplyCommercialEngagementConfiguration();
        builder.ApplyOperationalIntelligenceConfiguration();
        builder.ApplyReportingAndAnalyticsConfiguration();
        ApplyMillIsolation(builder);
        builder.UseSnakeCaseNamingConvention();
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        EnforceMillIsolation();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        EnforceMillIsolation();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void ApplyMillIsolation(ModelBuilder builder)
    {
        ConfigureMillScoped<ProductionManagement.Domain.Model.Aggregates.RawMaterialReception>(builder);
        ConfigureMillScoped<ProductionManagement.Domain.Model.Aggregates.ProductionBatch>(builder);
        ConfigureMillScoped<ProductionManagement.Domain.Model.Aggregates.ProductionRecord>(builder);
        ConfigureMillScoped<QualityAndYieldControl.Domain.Model.Aggregates.QualityAssessment>(builder);
        ConfigureMillScoped<QualityAndYieldControl.Domain.Model.Aggregates.WasteRecord>(builder);
        ConfigureMillScoped<AssetAndMaintenanceManagement.Domain.Model.Aggregates.Machine>(builder);
        ConfigureMillScoped<AssetAndMaintenanceManagement.Domain.Model.Aggregates.MaintenanceRecord>(builder);
        ConfigureMillScoped<OperationalReading>(builder);
        ConfigureMillScoped<OperationalAlert>(builder);
        ConfigureMillScoped<GeneratedReport>(builder);
    }

    private void ConfigureMillScoped<TEntity>(ModelBuilder builder) where TEntity : class
    {
        builder.Entity<TEntity>().Property<long>("MillId").HasDefaultValue(1L).IsRequired();
        builder.Entity<TEntity>().HasQueryFilter(entity =>
            EF.Property<long>(entity, "MillId") == CurrentMillId);
    }

    private void EnforceMillIsolation()
    {
        var entries = ChangeTracker.Entries()
            .Where(entry => entry.Metadata.FindProperty("MillId") is not null &&
                            entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted);

        foreach (var entry in entries)
        {
            if (CurrentMillId <= 0)
                throw new InvalidOperationException("Mill-scoped writes require an authenticated or trusted mill context.");

            var mill = entry.Property("MillId");
            if (entry.State == EntityState.Added)
            {
                mill.CurrentValue = CurrentMillId;
                continue;
            }

            if (Convert.ToInt64(mill.OriginalValue) != CurrentMillId ||
                Convert.ToInt64(mill.CurrentValue) != CurrentMillId)
                throw new InvalidOperationException("Cross-mill writes are not allowed.");
        }
    }
}
