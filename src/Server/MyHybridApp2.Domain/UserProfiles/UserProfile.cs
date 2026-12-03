using MyHybridApp2.Domain.Common;

namespace MyHybridApp2.Domain.UserProfiles;

public sealed class UserProfile : Entity
{
    public const int IdentitySubjectMaxLength = 200;
    public const int AvatarContentTypeMaxLength = 30;

    private UserProfile() { }

    public string IdentitySubject { get; private set; } = string.Empty;
    public byte[] Avatar { get; private set; } = [];
    public string AvatarContentType { get; private set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; private set; }

    public static UserProfile Create(
        string identitySubject,
        byte[] avatar,
        string avatarContentType,
        DateTimeOffset updatedAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(identitySubject);
        ArgumentNullException.ThrowIfNull(avatar);
        ArgumentException.ThrowIfNullOrWhiteSpace(avatarContentType);

        return new UserProfile
        {
            IdentitySubject = identitySubject,
            Avatar = avatar,
            AvatarContentType = avatarContentType,
            UpdatedAt = updatedAt
        };
    }

    public void UpdateAvatar(byte[] avatar, string avatarContentType, DateTimeOffset updatedAt)
    {
        ArgumentNullException.ThrowIfNull(avatar);
        ArgumentException.ThrowIfNullOrWhiteSpace(avatarContentType);

        Avatar = avatar;
        AvatarContentType = avatarContentType;
        UpdatedAt = updatedAt;
    }
}
