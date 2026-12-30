namespace MyHybridApp2.Application.UserProfiles;

public sealed record UserAvatar(byte[] Content, string ContentType);

public interface IUserProfileService
{
    Task<UserAvatar?> GetAvatarAsync(string identitySubject, CancellationToken cancellationToken);
    Task SaveAvatarAsync(
        string identitySubject,
        byte[] avatar,
        string contentType,
        CancellationToken cancellationToken);
}
