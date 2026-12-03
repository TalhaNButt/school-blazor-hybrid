using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MyHybridApp2.Identity.Codes;
using MyHybridApp2.Identity.Sessions;
using MyHybridApp2.Identity.Users;

namespace MyHybridApp2.Identity.Persistence.Configurations;

internal sealed class OneTimeCodeConfiguration : IEntityTypeConfiguration<OneTimeCode>
{
    public void Configure(EntityTypeBuilder<OneTimeCode> builder)
    {
        builder.ToTable("one_time_codes");
        builder.HasKey(code => code.Id);
        builder.Property(code => code.Purpose).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(code => code.CodeHash).HasMaxLength(OneTimeCode.CodeHashLength).IsRequired();
        builder.HasOne<AuthUser>()
            .WithMany()
            .HasForeignKey(code => code.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(code => new { code.UserId, code.Purpose, code.CreatedAt });
    }
}

internal sealed class UserSessionConfiguration : IEntityTypeConfiguration<UserSession>
{
    public void Configure(EntityTypeBuilder<UserSession> builder)
    {
        builder.ToTable("user_sessions");
        builder.HasKey(session => session.Id);
        builder.Property(session => session.DeviceName).HasMaxLength(UserSession.DeviceNameMaxLength).IsRequired();
        builder.Property(session => session.RevokedReason).HasMaxLength(UserSession.RevokedReasonMaxLength);
        builder.HasOne<AuthUser>()
            .WithMany()
            .HasForeignKey(session => session.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(session => session.UserId);
    }
}

internal sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("refresh_tokens");
        builder.HasKey(token => token.Id);
        builder.Property(token => token.TokenHash).HasMaxLength(RefreshToken.TokenHashLength).IsRequired();
        builder.HasOne<UserSession>()
            .WithMany()
            .HasForeignKey(token => token.SessionId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(token => token.TokenHash).IsUnique();
        builder.HasIndex(token => token.SessionId);
    }
}
