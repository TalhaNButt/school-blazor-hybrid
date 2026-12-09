using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MyHybridApp2.Domain.UserProfiles;

namespace MyHybridApp2.Infrastructure.Persistence.Configurations;

internal sealed class UserProfileConfiguration : IEntityTypeConfiguration<UserProfile>
{
    public void Configure(EntityTypeBuilder<UserProfile> builder)
    {
        builder.ToTable("user_profiles");
        builder.HasKey(profile => profile.Id);
        builder.Property(profile => profile.Id).HasDefaultValueSql("gen_random_uuid()");
        builder.Property(profile => profile.IdentitySubject)
            .HasMaxLength(UserProfile.IdentitySubjectMaxLength)
            .IsRequired();
        builder.Property(profile => profile.Avatar).HasColumnType("bytea").IsRequired();
        builder.Property(profile => profile.AvatarContentType)
            .HasMaxLength(UserProfile.AvatarContentTypeMaxLength)
            .IsRequired();
        builder.Property(profile => profile.UpdatedAt).IsRequired();
        builder.HasIndex(profile => profile.IdentitySubject).IsUnique();
    }
}
