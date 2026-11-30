using Microsoft.EntityFrameworkCore;
using Molinex.Platform.CommercialEngagement.Domain.Model.Aggregates;
using Molinex.Platform.CommercialEngagement.Domain.Model.ValueObjects;
using Molinex.Platform.Shared.Infrastructure.Persistence.EntityFrameworkCore.Configuration.ValueConverters;

namespace Molinex.Platform.CommercialEngagement.Infrastructure.Persistence.EntityFrameworkCore.Configuration.Extensions;

public static class ModelBuilderExtensions
{
    public static void ApplyCommercialEngagementConfiguration(this ModelBuilder builder)
    {
        builder.Entity<CommercialInquiry>(inquiry =>
        {
            inquiry.ToTable("commercial_inquiries");
            inquiry.HasKey(i => i.Id);
            inquiry.Property(i => i.Id)
                .HasConversion(new StronglyTypedIdConverter<CommercialInquiryId, long>(value => new CommercialInquiryId(value)))
                .ValueGeneratedOnAdd();
            inquiry.Property(i => i.FullName).HasMaxLength(CommercialInquiry.MaxTextLength).IsRequired();
            inquiry.Property(i => i.CompanyName).HasMaxLength(CommercialInquiry.MaxTextLength).IsRequired();
            inquiry.Property(i => i.Email)
                .HasConversion(email => email.Address, address => new ContactEmail(address))
                .HasMaxLength(ContactEmail.MaxLength).IsRequired();
            inquiry.Property(i => i.Message).HasMaxLength(CommercialInquiry.MaxTextLength).IsRequired();
            inquiry.Property(i => i.SubmittedAt).IsRequired();
        });

        builder.Entity<PlanPurchase>(purchase =>
        {
            purchase.ToTable("plan_purchases");
            purchase.HasKey(p => p.Id);
            purchase.Property(p => p.Email).HasMaxLength(254).IsRequired();
            purchase.Property(p => p.PlanCode).HasMaxLength(30).IsRequired();
            purchase.Property(p => p.TokenHash).HasMaxLength(64).IsRequired();
            purchase.Property(p => p.State)
                .HasConversion(state => state.ToCode(), code => PurchaseStateCodes.FromCode(code))
                .HasMaxLength(30).IsRequired();
            purchase.Property(p => p.CheckoutId).HasMaxLength(200);
            purchase.Property(p => p.CheckoutUrl).HasMaxLength(2048);
            purchase.Property(p => p.SubscriptionId).HasMaxLength(200);
            purchase.Property(p => p.LastPaymentEventAt);
            purchase.HasIndex(p => p.CheckoutId).IsUnique();
            purchase.HasIndex(p => p.SubscriptionId);
            purchase.HasIndex(p => new { p.MillId, p.State });
        });
    }
}
