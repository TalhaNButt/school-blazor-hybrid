using FluentValidation;
using MyHybridApp2.Application.Posts;
using MyHybridApp2.Application.UserProfiles;
using MyHybridApp2.Shared.Posts;

namespace MyHybridApp2.Application.Tests.Posts;

public sealed class CreatePostTests
{
    private readonly CreatePostRequestValidator _validator = new();

    [Fact]
    public async Task HandleAsync_ValidRequest_PersistsPostAndMapsType()
    {
        await using var db = TestDbContext.Create();
        var handler = new CreatePost(db, _validator, TimeProvider.System);
        var avatarBytes = new byte[] { 1, 2, 3 };

        var result = await handler.HandleAsync(
            new CreatePostRequest("Sunset", "https://example.com/a.jpg", "image/jpeg"),
            "Jane",
            new UserAvatar(avatarBytes, "image/png"),
            TestContext.Current.CancellationToken);
        avatarBytes[0] = 9;

        Assert.Equal(PostType.Image, result.Type);
        Assert.Equal("Jane", result.AuthorName);
        Assert.Equal("data:image/png;base64,AQID", result.AuthorAvatarUrl);
        Assert.Equal(new byte[] { 1, 2, 3 }, Assert.Single(db.Posts).AuthorAvatar);
    }

    [Fact]
    public async Task HandleAsync_InvalidRequest_ThrowsValidationException()
    {
        await using var db = TestDbContext.Create();
        var handler = new CreatePost(db, _validator, TimeProvider.System);

        await Assert.ThrowsAsync<ValidationException>(() =>
            handler.HandleAsync(
                new CreatePostRequest(null, null, null),
                "Jane",
                null,
                TestContext.Current.CancellationToken));
        Assert.Empty(db.Posts);
    }

    [Fact]
    public async Task HandleAsync_AuthorNameExceedsMaximum_ThrowsValidationException()
    {
        await using var db = TestDbContext.Create();
        var handler = new CreatePost(db, _validator, TimeProvider.System);

        await Assert.ThrowsAsync<ValidationException>(() =>
            handler.HandleAsync(
                new CreatePostRequest("Post content", null, null),
                new string('a', 101),
                null,
                TestContext.Current.CancellationToken));

        Assert.Empty(db.Posts);
    }

    [Theory]
    [InlineData(null, null, null)]
    [InlineData(null, "not-a-url", "image/jpeg")]
    [InlineData(null, "https://example.com/a.jpg", null)]
    public void Validator_RejectsInvalidRequests(string? text, string? mediaUrl, string? mediaType)
    {
        var result = _validator.Validate(new CreatePostRequest(text, mediaUrl, mediaType));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validator_AcceptsTextOnlyPost()
    {
        var result = _validator.Validate(new CreatePostRequest("Hello #dotnet", null, null));

        Assert.True(result.IsValid);
    }
}
