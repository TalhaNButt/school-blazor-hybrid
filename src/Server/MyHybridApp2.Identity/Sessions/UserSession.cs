namespace MyHybridApp2.Identity.Sessions;

/// <summary>
/// One signed-in device. Access tokens carry the session ID, so revoking the session cuts off the device.
/// Users can list and revoke their sessions (FR-AUTH-06).
/// </summary>
internal sealed class UserSession
{
    public const int DeviceNameMaxLength = 100;
    public const int RevokedReasonMaxLength = 50;

    private UserSession() { }

    public Guid Id { get; private set; } = Guid.CreateVersion7();
    public Guid UserId { get; private set; }
    public string DeviceName { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset LastSeenAt { get; private set; }

    /// <summary>Absolute limit. Refreshing never extends a session past this.</summary>
    public DateTimeOffset ExpiresAt { get; private set; }

    public DateTimeOffset? RevokedAt { get; private set; }
    public string? RevokedReason { get; private set; }

    public static UserSession Create(Guid userId, string deviceName, DateTimeOffset now, TimeSpan absoluteLifetime)
    {
        var name = string.IsNullOrWhiteSpace(deviceName) ? "Unknown device" : deviceName.Trim();
        return new UserSession
        {
            UserId = userId,
            DeviceName = name.Length > DeviceNameMaxLength ? name[..DeviceNameMaxLength] : name,
            CreatedAt = now,
            LastSeenAt = now,
            ExpiresAt = now.Add(absoluteLifetime)
        };
    }

    public bool IsActive(DateTimeOffset now) => RevokedAt is null && now < ExpiresAt;

    public void Touch(DateTimeOffset now) => LastSeenAt = now;

    public void Revoke(DateTimeOffset now, string reason)
    {
        if (RevokedAt is not null)
        {
            return;
        }

        RevokedAt = now;
        RevokedReason = reason.Length > RevokedReasonMaxLength ? reason[..RevokedReasonMaxLength] : reason;
    }
}

/// <summary>Why a session ended. Stored as text for support and security review.</summary>
internal static class SessionRevokedReasons
{
    public const string SignedOut = "signed-out";
    public const string RevokedByUser = "revoked-by-user";
    public const string PasswordChanged = "password-changed";
    public const string PasswordReset = "password-reset";
    public const string UserDeactivated = "user-deactivated";
    public const string RefreshTokenReuse = "refresh-token-reuse";
}
