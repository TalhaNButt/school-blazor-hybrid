using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MyHybridApp2.Identity.SecurityEvents;

namespace MyHybridApp2.Identity.Persistence.Configurations;

internal sealed class SecurityEventConfiguration : IEntityTypeConfiguration<SecurityEvent>
{
    public void Configure(EntityTypeBuilder<SecurityEvent> builder)
    {
        builder.ToTable("security_events");
        builder.HasKey(securityEvent => securityEvent.Id);
        builder.Property(securityEvent => securityEvent.EventType).HasMaxLength(SecurityEvent.EventTypeMaxLength).IsRequired();
        builder.Property(securityEvent => securityEvent.IpAddress).HasMaxLength(SecurityEvent.IpAddressMaxLength);
        builder.Property(securityEvent => securityEvent.Details).HasColumnType("jsonb");
        builder.HasIndex(securityEvent => new { securityEvent.UserId, securityEvent.OccurredAt });
        builder.HasIndex(securityEvent => new { securityEvent.EventType, securityEvent.OccurredAt });
    }
}
