using Microsoft.EntityFrameworkCore;
using Molinex.Platform.OperationalIntelligence.Domain.Model.Aggregates;

namespace Molinex.Platform.OperationalIntelligence.Infrastructure.Persistence.EntityFrameworkCore.Configuration.Extensions;

public static class ModelBuilderExtensions
{
    public static void ApplyOperationalIntelligenceConfiguration(this ModelBuilder builder)
    {
        builder.Entity<OperationalReading>(reading =>
        {
            reading.ToTable("operational_readings");
            reading.HasKey(r => r.Id);
            reading.Property(r => r.Id).ValueGeneratedOnAdd();
            reading.Property(r => r.Metric).HasMaxLength(40).IsRequired();
            reading.Property(r => r.Unit).HasMaxLength(30).IsRequired();
            reading.Property(r => r.Value).HasPrecision(18, 4);
            reading.Property(r => r.Minimum).HasPrecision(18, 4);
            reading.Property(r => r.Maximum).HasPrecision(18, 4);
            reading.Property(r => r.RecordedAt).IsRequired();
            reading.Property<long>("MillId").HasDefaultValue(1L).IsRequired();
            reading.HasIndex("MillId", nameof(OperationalReading.RecordedAt));
        });

        builder.Entity<OperationalAlert>(alert =>
        {
            alert.ToTable("operational_alerts");
            alert.HasKey(a => a.Id);
            alert.Property(a => a.Id).ValueGeneratedOnAdd();
            alert.Property(a => a.Message).HasMaxLength(500).IsRequired();
            alert.Property(a => a.Status).HasMaxLength(30).IsRequired();
            alert.Property(a => a.NotificationStatus).HasMaxLength(30).IsRequired();
            alert.HasOne(a => a.Reading).WithMany().HasForeignKey(a => a.ReadingId);
            alert.Property<long>("MillId").HasDefaultValue(1L).IsRequired();
            alert.HasIndex("MillId", nameof(OperationalAlert.NotificationStatus));
        });
    }
}
