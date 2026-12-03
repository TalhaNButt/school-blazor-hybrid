using Microsoft.AspNetCore.Identity;

namespace MyHybridApp2.Identity.Users;

/// <summary>
/// A person who can sign in. <see cref="IdentityUser{TKey}.Id"/> is the stable user ID stored in audit fields.
/// The sign-in name is the email address.
/// </summary>
internal sealed class AuthUser : IdentityUser<Guid>
{
    public const int DisplayNameMaxLength = 100;

    // Required by EF Core and UserManager.
    public AuthUser()
    {
        Id = Guid.CreateVersion7();
    }

    public string DisplayName { get; private set; } = string.Empty;
    public UserStatus Status { get; private set; } = UserStatus.Invited;
    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedByUserId { get; private set; }
    public DateTimeOffset? ActivatedAt { get; private set; }
    public DateTimeOffset? DeactivatedAt { get; private set; }
    public DateTimeOffset? LastSignInAt { get; private set; }

    /// <summary>An invited user exists but has no password and cannot sign in until the invitation is accepted.</summary>
    public static AuthUser CreateInvited(string email, string displayName, Guid? invitedByUserId, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);

        var trimmedEmail = email.Trim();
        return new AuthUser
        {
            Email = trimmedEmail,
            UserName = trimmedEmail,
            DisplayName = displayName.Trim(),
            Status = UserStatus.Invited,
            CreatedAt = now,
            CreatedByUserId = invitedByUserId,
            LockoutEnabled = true
        };
    }

    public bool CanSignIn => Status == UserStatus.Active;

    public void Activate(DateTimeOffset now)
    {
        Status = UserStatus.Active;
        ActivatedAt ??= now;
        DeactivatedAt = null;
    }

    public void Deactivate(DateTimeOffset now)
    {
        Status = UserStatus.Deactivated;
        DeactivatedAt = now;
    }

    public void RecordSignIn(DateTimeOffset now) => LastSignInAt = now;

    public void Rename(string displayName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        DisplayName = displayName.Trim();
    }
}

internal enum UserStatus
{
    Invited,
    Active,
    Deactivated
}
