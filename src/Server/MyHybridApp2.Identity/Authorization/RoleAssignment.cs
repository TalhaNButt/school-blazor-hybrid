using MyHybridApp2.Domain.Common;
using MyHybridApp2.Shared.Auth;

namespace MyHybridApp2.Identity.Authorization;

/// <summary>
/// Grants a user a role within one school, and for teachers within one section.
/// This is authorization scope, not tenant isolation: the IDs match the school and section IDs the API already uses.
/// </summary>
/// <remarks>
/// Assignments are never hard-deleted. <see cref="Revoke"/> keeps a record of who removed access and when.
/// Only the identity module's user-management service writes them, and it passes the actor explicitly.
/// </remarks>
internal sealed class RoleAssignment : IAuditable, ISoftDeletable
{
    public const int RoleMaxLength = 30;
    public const int SchoolIdMaxLength = 100;
    public const int SectionIdMaxLength = 100;

    private RoleAssignment() { }

    public Guid Id { get; private set; } = Guid.CreateVersion7();
    public Guid UserId { get; private set; }
    public string Role { get; private set; } = string.Empty;
    public string SchoolId { get; private set; } = string.Empty;
    public string? SectionId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedByUserId { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedByUserId { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }
    public Guid? DeletedByUserId { get; private set; }

    public bool IsActive => DeletedAt is null;

    public static RoleAssignment Create(
        Guid userId,
        string role,
        string schoolId,
        string? sectionId,
        Guid? actorId,
        DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(schoolId);
        if (!Roles.IsKnown(role))
        {
            throw new ArgumentException($"Unknown role '{role}'.", nameof(role));
        }

        var normalizedSection = string.IsNullOrWhiteSpace(sectionId) ? null : sectionId.Trim();
        if (role == Roles.Teacher && normalizedSection is null)
        {
            throw new ArgumentException("A teacher assignment needs a section.", nameof(sectionId));
        }

        if (role != Roles.Teacher && normalizedSection is not null)
        {
            throw new ArgumentException($"A {role} assignment applies to the whole school and cannot name a section.", nameof(sectionId));
        }

        return new RoleAssignment
        {
            UserId = userId,
            Role = role,
            SchoolId = schoolId.Trim(),
            SectionId = normalizedSection,
            CreatedAt = now,
            CreatedByUserId = actorId,
            UpdatedAt = now,
            UpdatedByUserId = actorId
        };
    }

    public void Revoke(Guid? actorId, DateTimeOffset now)
    {
        if (!IsActive)
        {
            return;
        }

        DeletedAt = now;
        DeletedByUserId = actorId;
        UpdatedAt = now;
        UpdatedByUserId = actorId;
    }
}
