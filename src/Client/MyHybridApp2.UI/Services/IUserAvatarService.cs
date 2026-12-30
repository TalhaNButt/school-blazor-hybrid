namespace MyHybridApp2.UI.Services;

public interface IUserAvatarService
{
    Task<string?> GetCurrentAvatarDataUriAsync(CancellationToken cancellationToken = default);
    Task UpdateCurrentAvatarAsync(
        Stream image,
        string contentType,
        CancellationToken cancellationToken = default);
}
