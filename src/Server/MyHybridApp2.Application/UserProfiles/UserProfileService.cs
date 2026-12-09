using Microsoft.EntityFrameworkCore;
using MyHybridApp2.Application.Abstractions;
using MyHybridApp2.Domain.UserProfiles;

namespace MyHybridApp2.Application.UserProfiles;

public sealed class UserProfileService(IAppDbContext db, TimeProvider timeProvider) : IUserProfileService
{
    public async Task<UserAvatar?> GetAvatarAsync(
        string identitySubject,
        CancellationToken cancellationToken)
    {
        var profile = await db.UserProfiles
            .AsNoTracking()
            .Where(item => item.IdentitySubject == identitySubject)
            .Select(item => new UserAvatar(item.Avatar, item.AvatarContentType))
            .SingleOrDefaultAsync(cancellationToken);

        return profile;
    }

    public async Task SaveAvatarAsync(
        string identitySubject,
        byte[] avatar,
        string contentType,
        CancellationToken cancellationToken)
    {
        var profile = await db.UserProfiles
            .SingleOrDefaultAsync(item => item.IdentitySubject == identitySubject, cancellationToken);
        var updatedAt = timeProvider.GetUtcNow();

        if (profile is null)
        {
            db.UserProfiles.Add(UserProfile.Create(identitySubject, avatar, contentType, updatedAt));
        }
        else
        {
            profile.UpdateAvatar(avatar, contentType, updatedAt);
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
