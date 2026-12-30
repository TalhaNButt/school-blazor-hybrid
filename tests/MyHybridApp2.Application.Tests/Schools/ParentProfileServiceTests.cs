using FluentValidation;
using MyHybridApp2.Application.Schools;
using MyHybridApp2.Contracts.Schools;

namespace MyHybridApp2.Application.Tests.Schools;

public sealed class ParentProfileServiceTests
{
    [Fact]
    public async Task SyncNameAndUpdateContactDetails_KeepIdentityNameAuthoritative()
    {
        await using var db = TestDbContext.Create();
        var service = new ParentProfileService(db, new UpdateParentProfileRequestValidator());

        Assert.Null(await service.GetAsync("parent-1", TestContext.Current.CancellationToken));

        var created = await service.SyncNameAsync(
            "parent-1",
            " Alex Parent ",
            TestContext.Current.CancellationToken);
        var updated = await service.UpdateContactDetailsAsync(
            "parent-1",
            "Alex Parent Updated",
            new UpdateParentProfileRequest(" +1 555-0101 ", " alex@example.test "),
            TestContext.Current.CancellationToken);
        var otherParent = await service.GetAsync("parent-2", TestContext.Current.CancellationToken);

        Assert.Equal("Alex Parent", created.Name);
        Assert.Null(created.PhoneNumber);
        Assert.Null(created.Email);
        Assert.Equal("Alex Parent Updated", updated.Name);
        Assert.Equal("+1 555-0101", updated.PhoneNumber);
        Assert.Equal("alex@example.test", updated.Email);
        Assert.Null(otherParent);
    }

    [Fact]
    public async Task UpdateContactDetails_RejectsInvalidContactDetails()
    {
        await using var db = TestDbContext.Create();
        var service = new ParentProfileService(db, new UpdateParentProfileRequestValidator());

        await Assert.ThrowsAsync<ValidationException>(() => service.UpdateContactDetailsAsync(
            "parent-1",
            "Keycloak Parent",
            new UpdateParentProfileRequest(null, "not-an-email"),
            TestContext.Current.CancellationToken));
    }
}
