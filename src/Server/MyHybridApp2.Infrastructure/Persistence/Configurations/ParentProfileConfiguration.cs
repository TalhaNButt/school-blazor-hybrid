using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MyHybridApp2.Domain.Schools;

namespace MyHybridApp2.Infrastructure.Persistence.Configurations;

internal sealed class ParentProfileConfiguration : IEntityTypeConfiguration<ParentProfile>
{
    public void Configure(EntityTypeBuilder<ParentProfile> builder)
    {
        builder.ToTable("parent_profiles");
        builder.HasKey(profile => profile.Id);
        builder.Property(profile => profile.Id).HasDefaultValueSql("gen_random_uuid()");
        builder.Property(profile => profile.IdentitySubject)
            .HasMaxLength(ParentProfile.IdentitySubjectMaxLength)
            .IsRequired();
        builder.Property(profile => profile.Name).HasMaxLength(ParentProfile.NameMaxLength).IsRequired();
        builder.Property(profile => profile.PhoneNumber).HasMaxLength(ParentProfile.PhoneNumberMaxLength);
        builder.Property(profile => profile.Email).HasMaxLength(ParentProfile.EmailMaxLength);
        builder.HasIndex(profile => profile.IdentitySubject).IsUnique();
    }
}
