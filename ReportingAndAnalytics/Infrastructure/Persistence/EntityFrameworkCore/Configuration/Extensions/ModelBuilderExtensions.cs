using Microsoft.EntityFrameworkCore;
using Molinex.Platform.ReportingAndAnalytics.Domain.Model.Aggregates;

namespace Molinex.Platform.ReportingAndAnalytics.Infrastructure.Persistence.EntityFrameworkCore.Configuration.Extensions;

public static class ModelBuilderExtensions
{
    public static void ApplyReportingAndAnalyticsConfiguration(this ModelBuilder builder)
    {
        builder.Entity<GeneratedReport>(report =>
        {
            report.ToTable("generated_reports");
            report.HasKey(r => r.Id);
            report.Property(r => r.SummaryJson).HasColumnType("longtext").IsRequired();
            report.Property<long>("MillId").HasDefaultValue(1L).IsRequired();
            report.HasIndex("MillId", nameof(GeneratedReport.CreatedAt));
        });
    }
}
