namespace MyHybridApp2.Domain.Common;

/// <summary>
/// Records who created and last changed a row, and when.
/// The persistence layer sets these values on save. Application code never sets them.
/// </summary>
public interface IAuditable
{
    DateTimeOffset CreatedAt { get; }
    Guid? CreatedByUserId { get; }
    DateTimeOffset UpdatedAt { get; }
    Guid? UpdatedByUserId { get; }
}

/// <summary>
/// Removing the entity marks it as deleted instead of erasing the row. Deleted rows are hidden from normal queries.
/// </summary>
public interface ISoftDeletable
{
    DateTimeOffset? DeletedAt { get; }
    Guid? DeletedByUserId { get; }
}
