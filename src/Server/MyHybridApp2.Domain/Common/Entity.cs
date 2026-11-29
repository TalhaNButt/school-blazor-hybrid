namespace MyHybridApp2.Domain.Common;

/// <summary>
/// Base type for all entities.
/// Cross-cutting columns (e.g. a future SchoolId/TenantId for multi-school support) belong here.
/// </summary>
/// <remarks>
/// The audit and soft-delete values are set only by the persistence layer on save. The setters are private
/// so no domain method or request DTO can assign them.
/// </remarks>
public abstract class Entity : IAuditable, ISoftDeletable
{
    public Guid Id { get; protected set; } = Guid.CreateVersion7();

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedByUserId { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedByUserId { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }
    public Guid? DeletedByUserId { get; private set; }
}
