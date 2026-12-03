namespace MyHybridApp2.Identity.Sessions;

/// <summary>
/// A single-use refresh token for a session. Only a SHA-256 hash is stored.
/// Each refresh consumes the token and issues a replacement. Presenting a consumed token revokes the whole session.
/// </summary>
internal sealed class RefreshToken
{
    public const int TokenHashLength = 32;

    private RefreshToken() { }

    public Guid Id { get; private set; } = Guid.CreateVersion7();
    public Guid SessionId { get; private set; }
    public byte[] TokenHash { get; private set; } = [];
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset? ConsumedAt { get; private set; }
    public Guid? ReplacedByTokenId { get; private set; }

    public static RefreshToken Create(Guid sessionId, byte[] tokenHash, DateTimeOffset now, DateTimeOffset expiresAt)
    {
        if (tokenHash.Length != TokenHashLength)
        {
            throw new ArgumentException($"Token hash must be {TokenHashLength} bytes.", nameof(tokenHash));
        }

        return new RefreshToken
        {
            SessionId = sessionId,
            TokenHash = tokenHash,
            CreatedAt = now,
            ExpiresAt = expiresAt
        };
    }
}
