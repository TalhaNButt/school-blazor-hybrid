namespace MyHybridApp2.Identity.Codes;

/// <summary>
/// A short code emailed to a user for accepting an invitation or resetting a password.
/// Only a SHA-256 hash is stored. A code is single-use, expires, and stops working after too many wrong attempts.
/// </summary>
internal sealed class OneTimeCode
{
    public const int CodeHashLength = 32;

    private OneTimeCode() { }

    public Guid Id { get; private set; } = Guid.CreateVersion7();
    public Guid UserId { get; private set; }
    public OneTimeCodePurpose Purpose { get; private set; }
    public byte[] CodeHash { get; private set; } = [];
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public int FailedAttempts { get; private set; }
    public DateTimeOffset? ConsumedAt { get; private set; }

    public static OneTimeCode Create(
        Guid userId,
        OneTimeCodePurpose purpose,
        byte[] codeHash,
        DateTimeOffset now,
        TimeSpan lifetime)
    {
        if (codeHash.Length != CodeHashLength)
        {
            throw new ArgumentException($"Code hash must be {CodeHashLength} bytes.", nameof(codeHash));
        }

        return new OneTimeCode
        {
            UserId = userId,
            Purpose = purpose,
            CodeHash = codeHash,
            CreatedAt = now,
            ExpiresAt = now.Add(lifetime)
        };
    }

    public bool IsUsable(DateTimeOffset now, int maxFailedAttempts) =>
        ConsumedAt is null && now < ExpiresAt && FailedAttempts < maxFailedAttempts;

    public void RecordFailedAttempt() => FailedAttempts++;

    public void Consume(DateTimeOffset now) => ConsumedAt ??= now;
}

internal enum OneTimeCodePurpose
{
    Invitation,
    PasswordReset
}
