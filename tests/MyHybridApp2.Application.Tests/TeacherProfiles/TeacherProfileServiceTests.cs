using MyHybridApp2.Application.TeacherProfiles;
using MyHybridApp2.Domain.TeacherProfiles;

namespace MyHybridApp2.Application.Tests.TeacherProfiles;

public sealed class TeacherProfileServiceTests
{
    [Fact]
    public async Task GetAsync_ReturnsOnlyTheProfileMatchingTheIdentitySubject()
    {
        await using var db = TestDbContext.Create();
        db.TeacherProfiles.AddRange(
            TeacherProfile.Create("teacher-subject", "Ada", "Byron", "Lovelace"),
            TeacherProfile.Create("another-subject", "Grace", "Hopper"));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var service = new TeacherProfileService(db);

        var profile = await service.GetAsync("teacher-subject", TestContext.Current.CancellationToken);
        var missingProfile = await service.GetAsync("unknown-subject", TestContext.Current.CancellationToken);

        Assert.NotNull(profile);
        Assert.Equal("Ada", profile.FirstName);
        Assert.Equal("Lovelace", profile.MiddleName);
        Assert.Equal("Byron", profile.LastName);
        Assert.Null(missingProfile);
    }
}
