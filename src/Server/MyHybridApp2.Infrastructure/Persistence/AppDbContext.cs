using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using MyHybridApp2.Application.Abstractions;
using MyHybridApp2.Domain.Calendar;
using MyHybridApp2.Domain.ClassRecords;
using MyHybridApp2.Domain.Common;
using MyHybridApp2.Domain.Posts;

namespace MyHybridApp2.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IAppDbContext
{
    /// <summary>Name of the query filter that hides soft-deleted rows. Use with <c>IgnoreQueryFilters([...])</c>.</summary>
    public const string SoftDeleteFilter = "SoftDelete";

    public DbSet<CalendarEvent> CalendarEvents => Set<CalendarEvent>();
    public DbSet<StudentAttendance> StudentAttendances => Set<StudentAttendance>();
    public DbSet<StudentDiaryEntry> StudentDiaryEntries => Set<StudentDiaryEntry>();
    public DbSet<Post> Posts => Set<Post>();
    public DbSet<PostComment> PostComments => Set<PostComment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes()
                     .Where(type => typeof(ISoftDeletable).IsAssignableFrom(type.ClrType)))
        {
            var entity = Expression.Parameter(entityType.ClrType, "entity");
            var isNotDeleted = Expression.Lambda(
                Expression.Equal(
                    Expression.Property(entity, nameof(ISoftDeletable.DeletedAt)),
                    Expression.Constant(null, typeof(DateTimeOffset?))),
                entity);

            modelBuilder.Entity(entityType.ClrType).HasQueryFilter(SoftDeleteFilter, isNotDeleted);
        }
    }
}
