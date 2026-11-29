using MyHybridApp2.Application.Abstractions;

namespace MyHybridApp2.Infrastructure.Persistence.Auditing;

/// <summary>Scoped per request or per background unit of work, so actors never leak between operations.</summary>
internal sealed class ActorContext(ICurrentUser currentUser) : IActorContext
{
    public bool IsSystem { get; private set; }

    public Guid? ActorId => IsSystem ? SystemActor.Id : currentUser.UserId;

    public void UseSystemActor()
    {
        if (currentUser.IsAuthenticated)
        {
            throw new InvalidOperationException(
                "A scope that belongs to an authenticated user cannot switch to the system actor.");
        }

        IsSystem = true;
    }
}

/// <summary>
/// Used until the identity module registers its own <see cref="ICurrentUser"/>. Every operation is anonymous.
/// </summary>
internal sealed class AnonymousCurrentUser : ICurrentUser
{
    public bool IsAuthenticated => false;

    public Guid? UserId => null;
}
