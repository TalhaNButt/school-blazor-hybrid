using System.Net;
using System.Net.Http.Json;
using System.Net.Http.Headers;
using MyHybridApp2.Shared.Posts;

namespace MyHybridApp2.Api.IntegrationTests;

public sealed class PostEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Health_ReturnsOk()
    {
        var response = await _client.GetAsync("/health", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task ApiEndpoints_RejectAnonymousRequests()
    {
        using var anonymousClient = factory.CreateClient();
        anonymousClient.DefaultRequestHeaders.Add("X-Test-Anonymous", "true");

        var response = await anonymousClient.GetAsync(
            "/api/posts",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CreatePost_ThenGetById_RoundTrips()
    {
        var ct = TestContext.Current.CancellationToken;

        var create = await _client.PostAsJsonAsync(
            "/api/posts", new CreatePostRequest("Hello #dotnet", null, null), ct);
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var created = await create.Content.ReadFromJsonAsync<PostResponse>(ct);

        var fetched = await _client.GetFromJsonAsync<PostResponse>($"/api/posts/{created!.Id}", ct);

        Assert.Equal("Hello #dotnet", fetched!.ContentText);
        Assert.Equal("integration.test", fetched.AuthorName);
        Assert.Equal(PostType.Text, fetched.Type);
    }

    [Fact]
    public async Task Like_IncrementsCounter()
    {
        var ct = TestContext.Current.CancellationToken;
        var create = await _client.PostAsJsonAsync(
            "/api/posts", new CreatePostRequest("Like me", null, null), ct);
        var created = await create.Content.ReadFromJsonAsync<PostResponse>(ct);

        var like = await _client.PostAsync($"/api/posts/{created!.Id}/like", content: null, ct);
        var liked = await like.Content.ReadFromJsonAsync<PostResponse>(ct);

        Assert.Equal(1, liked!.LikeCount);
    }

    [Fact]
    public async Task CreatePost_Invalid_ReturnsValidationProblem()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/posts", new CreatePostRequest(" ", null, null), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task GetById_Unknown_ReturnsNotFound()
    {
        var response = await _client.GetAsync($"/api/posts/{Guid.NewGuid()}", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task PostComments_CreateAndList_PreservesAuthorContentAndTimestamp()
    {
        var ct = TestContext.Current.CancellationToken;
        var avatar = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1 };
        var postResponse = await _client.PostAsJsonAsync(
            "/api/posts", new CreatePostRequest("Comment on this", null, null), ct);
        var post = await postResponse.Content.ReadFromJsonAsync<PostResponse>(ct);
        await UploadAvatarAsync(avatar, ct);

        var createResponse = await _client.PostAsJsonAsync(
            $"/api/posts/{post!.Id}/comments",
            new CreatePostCommentRequest("A useful comment."),
            ct);

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        Assert.NotNull(createResponse.Headers.Location);
        var created = await createResponse.Content.ReadFromJsonAsync<PostCommentResponse>(ct);
        Assert.NotNull(created);
        Assert.Equal(post.Id, created.PostId);
        Assert.Equal("integration.test", created.AuthorName);
        Assert.Equal("A useful comment.", created.Content);
        Assert.Equal($"data:image/png;base64,{Convert.ToBase64String(avatar)}", created.AuthorAvatarUrl);
        Assert.InRange(
            (DateTimeOffset.UtcNow - created.CreatedAt).Duration(),
            TimeSpan.Zero,
            TimeSpan.FromMinutes(1));

        var secondCreateResponse = await _client.PostAsJsonAsync(
            $"/api/posts/{post.Id}/comments",
            new CreatePostCommentRequest("A second comment."),
            ct);
        Assert.Equal(HttpStatusCode.Created, secondCreateResponse.StatusCode);
        var secondCreated = await secondCreateResponse.Content.ReadFromJsonAsync<PostCommentResponse>(ct);
        Assert.NotNull(secondCreated);

        var list = await _client.GetFromJsonAsync<List<PostCommentResponse>>(
            $"/api/posts/{post.Id}/comments",
            ct);
        var fetched = await _client.GetFromJsonAsync<PostCommentResponse>(
            $"/api/posts/{post.Id}/comments/{created.Id}",
            ct);
        var postWithComments = await _client.GetFromJsonAsync<PostResponse>($"/api/posts/{post.Id}", ct);
        var feed = await _client.GetFromJsonAsync<List<PostResponse>>("/api/posts", ct);

        Assert.NotNull(list);
        Assert.Equal(2, list.Count);
        Assert.Contains(created, list);
        Assert.Contains(secondCreated, list);
        Assert.Equal(created, fetched);
        Assert.Equal(2, postWithComments!.CommentCount);
        Assert.Equal(2, Assert.Single(feed!, item => item.Id == post.Id).CommentCount);
    }

    [Fact]
    public async Task PostComments_InvalidRequest_ReturnsValidationProblem()
    {
        var ct = TestContext.Current.CancellationToken;
        var postResponse = await _client.PostAsJsonAsync(
            "/api/posts", new CreatePostRequest("Comment on this", null, null), ct);
        var post = await postResponse.Content.ReadFromJsonAsync<PostResponse>(ct);

        var response = await _client.PostAsJsonAsync(
            $"/api/posts/{post!.Id}/comments",
            new CreatePostCommentRequest(" "),
            ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task PostComments_UnknownPost_ReturnsNotFound()
    {
        var response = await _client.GetAsync(
            $"/api/posts/{Guid.NewGuid()}/comments",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task CreatePost_SnapshotsAuthenticatedAuthorAndAvatar()
    {
        var ct = TestContext.Current.CancellationToken;
        var originalAvatar = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1 };
        var updatedAvatar = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 2 };

        await UploadAvatarAsync(originalAvatar, ct);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/posts")
        {
            Content = JsonContent.Create(new CreatePostRequest("A post", null, null))
        };
        request.Headers.Add("X-Test-Given-Name", "Taylor");
        request.Headers.Add("X-Test-Family-Name", "Example");
        using var createResponse = await _client.SendAsync(request, ct);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<PostResponse>(ct);

        await UploadAvatarAsync(updatedAvatar, ct);

        var fetched = await _client.GetFromJsonAsync<PostResponse>($"/api/posts/{created!.Id}", ct);
        var feed = await _client.GetFromJsonAsync<List<PostResponse>>("/api/posts", ct);
        var fromFeed = Assert.Single(feed!, post => post.Id == created.Id);

        Assert.Equal("Taylor Example", created.AuthorName);
        Assert.Equal($"data:image/png;base64,{Convert.ToBase64String(originalAvatar)}", created.AuthorAvatarUrl);
        Assert.Equal($"data:image/png;base64,{Convert.ToBase64String(originalAvatar)}", fetched!.AuthorAvatarUrl);
        Assert.Equal(created.AuthorName, fetched.AuthorName);
        Assert.Equal(created.AuthorAvatarUrl, fromFeed.AuthorAvatarUrl);
    }

    private async Task UploadAvatarAsync(byte[] avatar, CancellationToken cancellationToken)
    {
        using var content = new ByteArrayContent(avatar);
        content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        using var response = await _client.PutAsync("/api/me/avatar", content, cancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }
}
