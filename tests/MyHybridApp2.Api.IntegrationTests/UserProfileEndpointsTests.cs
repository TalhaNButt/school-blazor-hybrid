using System.Net;

namespace MyHybridApp2.Api.IntegrationTests;

public sealed class UserProfileEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Avatar_CanBeUploadedAndReadByTheAuthenticatedUser()
    {
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Subject", $"avatar-user-{Guid.NewGuid():N}");
        var image = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x01 };
        using var content = new ByteArrayContent(image);
        content.Headers.ContentType = new("image/png");

        var upload = await client.PutAsync("/api/me/avatar", content, TestContext.Current.CancellationToken);
        var fetched = await client.GetAsync("/api/me/avatar", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, upload.StatusCode);
        Assert.Equal(HttpStatusCode.OK, fetched.StatusCode);
        Assert.Equal("image/png", fetched.Content.Headers.ContentType?.MediaType);
        Assert.Equal(image, await fetched.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken));
        Assert.Equal("private, no-store", fetched.Headers.CacheControl?.ToString());
    }

    [Fact]
    public async Task Avatar_IsNotAvailableToAnotherAuthenticatedUser()
    {
        var subject = $"avatar-owner-{Guid.NewGuid():N}";
        using var owner = factory.CreateClient();
        owner.DefaultRequestHeaders.Add("X-Test-Subject", subject);
        using var content = new ByteArrayContent([0xFF, 0xD8, 0xFF, 0x01]);
        content.Headers.ContentType = new("image/jpeg");

        var upload = await owner.PutAsync("/api/me/avatar", content, TestContext.Current.CancellationToken);

        using var otherUser = factory.CreateClient();
        otherUser.DefaultRequestHeaders.Add("X-Test-Subject", $"other-{Guid.NewGuid():N}");
        var fetched = await otherUser.GetAsync("/api/me/avatar", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, upload.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, fetched.StatusCode);
    }

    [Fact]
    public async Task Avatar_RejectsContentThatDoesNotMatchItsImageType()
    {
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Subject", $"invalid-avatar-{Guid.NewGuid():N}");
        using var content = new ByteArrayContent([0x00, 0x01, 0x02]);
        content.Headers.ContentType = new("image/png");

        var response = await client.PutAsync("/api/me/avatar", content, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Avatar_RejectsImagesLargerThanTheUploadLimit()
    {
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Subject", $"oversized-avatar-{Guid.NewGuid():N}");
        using var content = new ByteArrayContent(new byte[2 * 1024 * 1024 + 1]);
        content.Headers.ContentType = new("image/png");

        var response = await client.PutAsync("/api/me/avatar", content, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
    }
}
