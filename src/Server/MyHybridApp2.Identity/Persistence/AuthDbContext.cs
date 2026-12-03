using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MyHybridApp2.Identity.Authorization;
using MyHybridApp2.Identity.Codes;
using MyHybridApp2.Identity.SecurityEvents;
using MyHybridApp2.Identity.Sessions;
using MyHybridApp2.Identity.Users;

namespace MyHybridApp2.Identity.Persistence;

/// <summary>
/// Identity data in the "auth" schema of the application database, with its own migrations.
/// Business tables never reference these tables by foreign key. Audit columns hold plain user IDs.
/// </summary>
internal sealed class AuthDbContext(DbContextOptions<AuthDbContext> options)
    : IdentityUserContext<AuthUser, Guid>(options)
{
    public const string Schema = "auth";

    public DbSet<RoleAssignment> RoleAssignments => Set<RoleAssignment>();
    public DbSet<OneTimeCode> OneTimeCodes => Set<OneTimeCode>();
    public DbSet<UserSession> Sessions => Set<UserSession>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<SecurityEvent> SecurityEvents => Set<SecurityEvent>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.HasDefaultSchema(Schema);
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("user_claims");
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("user_logins");
        builder.Entity<IdentityUserToken<Guid>>().ToTable("user_tokens");

        builder.ApplyConfigurationsFromAssembly(typeof(AuthDbContext).Assembly);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        GuardAppendOnlyAndRevocableEntities();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        GuardAppendOnlyAndRevocableEntities();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void GuardAppendOnlyAndRevocableEntities()
    {
        foreach (var entry in ChangeTracker.Entries())
        {
            switch (entry.Entity)
            {
                case SecurityEvent when entry.State is EntityState.Modified or EntityState.Deleted:
                    throw new InvalidOperationException("Security events are append-only.");
                case RoleAssignment when entry.State is EntityState.Deleted:
                    throw new InvalidOperationException("Role assignments are revoked, never deleted. Call RoleAssignment.Revoke.");
            }
        }
    }
}
