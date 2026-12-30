namespace MyHybridApp2.Application.Abstractions;

public interface IChildAvatarStorage
{
    Task<string> SaveAsync(
        byte[] image,
        string extension,
        CancellationToken cancellationToken);

    Task<StoredChildAvatar?> OpenReadAsync(
        string storageKey,
        CancellationToken cancellationToken);

    Task DeleteAsync(string storageKey, CancellationToken cancellationToken);
}

public sealed record StoredChildAvatar(Stream Content, string ContentType);
