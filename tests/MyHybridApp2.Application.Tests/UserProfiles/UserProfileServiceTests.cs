using MyHybridApp2.Application.UserProfiles;

namespace MyHybridApp2.Application.Tests.UserProfiles;

public sealed class UserProfileServiceTests
{
    [Fact]
    public async Task SaveAvatar_AssociatesAndUpdatesAvatarByIdentitySubject()
    {
        await using var db = TestDbContext.Create();
        var service = new UserProfileService(db, TimeProvider.System);
        var cancellationToken = TestContext.Current.CancellationToken;
        var originalAvatar = new byte[] { 1, 2, 3 };
        var updatedAvatar = new byte[] { 4, 5, 6 };

        await service.SaveAvatarAsync("keycloak-subject", originalAvatar, "image/png", cancellationToken);
        await service.SaveAvatarAsync("keycloak-subject", updatedAvatar, "image/jpeg", cancellationToken);

        var avatar = await service.GetAvatarAsync("keycloak-subject", cancellationToken);
        var unrelatedUserAvatar = await service.GetAvatarAsync("another-subject", cancellationToken);

        Assert.NotNull(avatar);
        Assert.Equal(updatedAvatar, avatar.Content);
        Assert.Equal("image/jpeg", avatar.ContentType);
        Assert.Null(unrelatedUserAvatar);
    }
}
