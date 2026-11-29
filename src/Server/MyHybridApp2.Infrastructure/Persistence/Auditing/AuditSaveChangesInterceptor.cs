using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using MyHybridApp2.Application.Abstractions;
using MyHybridApp2.Domain.Common;

namespace MyHybridApp2.Infrastructure.Persistence.Auditing;

/// <summary>
/// Sets audit fields and turns deletes into soft deletes for every <see cref="IAuditable"/> /
/// <see cref="ISoftDeletable"/> entity saved through EF Core.
/// </summary>
/// <remarks>
/// Not covered: <c>ExecuteUpdate</c>, <c>ExecuteDelete</c> and raw SQL. They skip the change tracker, so code that uses
/// them must set or justify the audit columns itself.
/// </remarks>
internal sealed class AuditSaveChangesInterceptor(IActorContext actor, TimeProvider timeProvider) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Apply(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Apply(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void Apply(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        var now = TruncateToMicroseconds(timeProvider.GetUtcNow());
        var actorId = actor.ActorId;

        foreach (var entry in context.ChangeTracker.Entries().ToList())
        {
            var isSoftDelete = false;
            if (entry.State == EntityState.Deleted && entry.Entity is ISoftDeletable)
            {
                entry.State = EntityState.Modified;
                isSoftDelete = true;
            }

            if (entry.Entity is IAuditable)
            {
                switch (entry.State)
                {
                    case EntityState.Added:
                        Set(entry, nameof(IAuditable.CreatedAt), now);
                        Set(entry, nameof(IAuditable.CreatedByUserId), actorId);
                        Set(entry, nameof(IAuditable.UpdatedAt), now);
                        Set(entry, nameof(IAuditable.UpdatedByUserId), actorId);
                        break;
                    case EntityState.Modified:
                        // Creation fields can never change after insert, whatever the caller did.
                        Restore(entry, nameof(IAuditable.CreatedAt));
                        Restore(entry, nameof(IAuditable.CreatedByUserId));
                        Set(entry, nameof(IAuditable.UpdatedAt), now);
                        Set(entry, nameof(IAuditable.UpdatedByUserId), actorId);
                        break;
                }
            }

            if (entry.Entity is ISoftDeletable)
            {
                switch (entry.State)
                {
                    case EntityState.Added:
                        Set(entry, nameof(ISoftDeletable.DeletedAt), null);
                        Set(entry, nameof(ISoftDeletable.DeletedByUserId), null);
                        break;
                    case EntityState.Modified when isSoftDelete:
                        Set(entry, nameof(ISoftDeletable.DeletedAt), now);
                        Set(entry, nameof(ISoftDeletable.DeletedByUserId), actorId);
                        break;
                    case EntityState.Modified:
                        // Only a delete sets the deletion fields. A restore feature will need an explicit path.
                        Restore(entry, nameof(ISoftDeletable.DeletedAt));
                        Restore(entry, nameof(ISoftDeletable.DeletedByUserId));
                        break;
                }
            }
        }
    }

    private static void Set(EntityEntry entry, string propertyName, object? value) =>
        entry.Property(propertyName).CurrentValue = value;

    private static void Restore(EntityEntry entry, string propertyName)
    {
        var property = entry.Property(propertyName);
        property.CurrentValue = property.OriginalValue;
        property.IsModified = false;
    }

    // PostgreSQL stores microseconds. Truncating keeps the in-memory value equal to what is read back.
    private static DateTimeOffset TruncateToMicroseconds(DateTimeOffset value) =>
        value.AddTicks(-(value.Ticks % 10));
}
