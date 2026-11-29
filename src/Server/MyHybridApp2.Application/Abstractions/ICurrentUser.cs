namespace MyHybridApp2.Application.Abstractions;

/// <summary>
/// The authenticated user behind the current operation, resolved by the identity module from a validated token.
/// Never populated from headers, query strings or request bodies.
/// </summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }

    /// <summary>Stable, immutable user ID. <see langword="null"/> when the operation is anonymous.</summary>
    Guid? UserId { get; }
}
