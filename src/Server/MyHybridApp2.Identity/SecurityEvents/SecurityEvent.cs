namespace MyHybridApp2.Identity.SecurityEvents;

/// <summary>
/// An append-only record of a security-relevant action (FR-AUD-01, FR-ADM-12). A database trigger rejects updates and deletes.
/// </summary>
/// <remarks>
/// Never store passwords, tokens, one-time codes or authorization headers here. <see cref="Details"/> is JSON for
/// non-sensitive context only, such as the role granted or the reason a session ended.
/// </remarks>
internal sealed class SecurityEvent
{
    public const int EventTypeMaxLength = 50;
    public const int IpAddressMaxLength = 45;

    private SecurityEvent() { }

    public Guid Id { get; private set; } = Guid.CreateVersion7();
    public DateTimeOffset OccurredAt { get; private set; }
    public string EventType { get; private set; } = string.Empty;

    /// <summary>The account the event is about. No foreign key, so the record survives account deletion.</summary>
    public Guid? UserId { get; private set; }

    /// <summary>Who caused it, when that is not the account itself (for example a principal deactivating a teacher).</summary>
    public Guid? ActorUserId { get; private set; }

    public Guid? SessionId { get; private set; }
    public string? IpAddress { get; private set; }
    public string? Details { get; private set; }

    public static SecurityEvent Create(
        string eventType,
        DateTimeOffset occurredAt,
        Guid? userId = null,
        Guid? actorUserId = null,
        Guid? sessionId = null,
        string? ipAddress = null,
        string? detailsJson = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(eventType);
        return new SecurityEvent
        {
            EventType = eventType,
            OccurredAt = occurredAt,
            UserId = userId,
            ActorUserId = actorUserId,
            SessionId = sessionId,
            IpAddress = ipAddress is { Length: > IpAddressMaxLength } ? ipAddress[..IpAddressMaxLength] : ipAddress,
            Details = detailsJson
        };
    }
}

internal static class SecurityEventTypes
{
    public const string SignInSucceeded = "sign-in.succeeded";
    public const string SignInFailed = "sign-in.failed";
    public const string AccountLockedOut = "account.locked-out";
    public const string SignedOut = "sign-out";
    public const string SessionRevoked = "session.revoked";
    public const string RefreshTokenReuseDetected = "refresh-token.reuse-detected";
    public const string InvitationSent = "invitation.sent";
    public const string InvitationAccepted = "invitation.accepted";
    public const string InvitationCodeFailed = "invitation.code-failed";
    public const string PasswordResetRequested = "password-reset.requested";
    public const string PasswordResetCompleted = "password-reset.completed";
    public const string PasswordResetCodeFailed = "password-reset.code-failed";
    public const string PasswordChanged = "password.changed";
    public const string UserDeactivated = "user.deactivated";
    public const string UserReactivated = "user.reactivated";
    public const string RoleAssigned = "role.assigned";
    public const string RoleRevoked = "role.revoked";
    public const string AuthorizationDenied = "authorization.denied";
}
