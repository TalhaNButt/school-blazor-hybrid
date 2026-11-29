namespace MyHybridApp2.Application.Abstractions;

/// <summary>
/// Who is responsible for the changes saved in the current scope. Audit fields are filled from this.
/// </summary>
/// <remarks>
/// By default the actor is the <see cref="ICurrentUser"/>. Background jobs, seeding and maintenance commands call
/// <see cref="UseSystemActor"/> once on their own DI scope so their changes are recorded as the system,
/// never as a real user.
/// </remarks>
public interface IActorContext
{
    /// <summary>The user ID to record, <see cref="SystemActor.Id"/> for system work, or <see langword="null"/> when anonymous.</summary>
    Guid? ActorId { get; }

    bool IsSystem { get; }

    /// <summary>Marks this scope as system work. Throws if the scope belongs to an authenticated user.</summary>
    void UseSystemActor();
}

public static class SystemActor
{
    /// <summary>Well-known ID recorded in audit fields for changes made by the system rather than a person.</summary>
    public static readonly Guid Id = new("00000000-0000-0000-0000-000000000001");
}
