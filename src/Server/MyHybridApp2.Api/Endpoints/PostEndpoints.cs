using MyHybridApp2.Application.Posts;
using MyHybridApp2.Application.UserProfiles;
using MyHybridApp2.Shared.Posts;
using System.Security.Claims;

namespace MyHybridApp2.Api.Endpoints;

internal static class PostEndpoints
{
    public static IEndpointRouteBuilder MapPostEndpoints(this IEndpointRouteBuilder app)
    {
        var posts = app.MapGroup("/api/posts")
            .WithTags("Posts")
            .RequireAuthorization();

        posts.MapGet("/", (GetPosts handler, CancellationToken ct) => handler.HandleAsync(ct))
            .WithName("GetPosts");

        posts.MapGet("/{id:guid}", (Guid id, GetPostById handler, CancellationToken ct) => handler.HandleAsync(id, ct))
            .WithName("GetPostById");

        posts.MapPost("/", async (
                CreatePostRequest request,
                CreatePost handler,
                IUserProfileService profiles,
                ClaimsPrincipal user,
                CancellationToken ct) =>
            {
                var subject = user.FindFirstValue("sub");
                var avatar = string.IsNullOrWhiteSpace(subject)
                    ? null
                    : await profiles.GetAvatarAsync(subject, ct);
                var post = await handler.HandleAsync(
                    request,
                    GetDisplayName(user),
                    avatar,
                    ct);
                return TypedResults.CreatedAtRoute(post, "GetPostById", new { id = post.Id });
            })
            .WithName("CreatePost")
            .ProducesValidationProblem();

        posts.MapGet("/{postId:guid}/comments", (Guid postId, GetPostComments handler, CancellationToken ct) =>
                handler.HandleAsync(postId, ct))
            .WithName("GetPostComments")
            .WithSummary("Get comments for a post")
            .ProducesProblem(StatusCodes.Status404NotFound);

        posts.MapGet("/{postId:guid}/comments/{commentId:guid}",
                (Guid postId, Guid commentId, GetPostCommentById handler, CancellationToken ct) =>
                    handler.HandleAsync(postId, commentId, ct))
            .WithName("GetPostCommentById")
            .WithSummary("Get a comment by ID")
            .ProducesProblem(StatusCodes.Status404NotFound);

        posts.MapPost("/{postId:guid}/comments",
                async (
                    Guid postId,
                    CreatePostCommentRequest request,
                    CreatePostComment handler,
                    IUserProfileService profiles,
                    ClaimsPrincipal user,
                    CancellationToken ct) =>
                {
                    var subject = user.FindFirstValue("sub");
                    var avatar = string.IsNullOrWhiteSpace(subject)
                        ? null
                        : await profiles.GetAvatarAsync(subject, ct);
                    var comment = await handler.HandleAsync(
                        postId,
                        request,
                        GetDisplayName(user),
                        avatar,
                        ct);
                    return TypedResults.CreatedAtRoute(
                        comment,
                        "GetPostCommentById",
                        new { postId, commentId = comment.Id });
                })
            .WithName("CreatePostComment")
            .WithSummary("Add a comment to a post")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        MapInteraction(posts, "/{id:guid}/like", PostInteraction.Like, isPost: true);
        MapInteraction(posts, "/{id:guid}/like", PostInteraction.Unlike, isPost: false);
        MapInteraction(posts, "/{id:guid}/favorite", PostInteraction.Favorite, isPost: true);
        MapInteraction(posts, "/{id:guid}/favorite", PostInteraction.Unfavorite, isPost: false);
        MapInteraction(posts, "/{id:guid}/share", PostInteraction.Share, isPost: true);

        return app;
    }

    private static string GetDisplayName(ClaimsPrincipal user)
    {
        var fullName = string.Join(' ', new[]
        {
            user.FindFirstValue("given_name"),
            user.FindFirstValue("family_name")
        }.Where(name => !string.IsNullOrWhiteSpace(name)));

        return !string.IsNullOrWhiteSpace(fullName)
            ? fullName
            : user.FindFirstValue("name")
                ?? user.FindFirstValue("preferred_username")
                ?? user.FindFirstValue(ClaimTypes.Name)
                ?? user.FindFirstValue("sub")
                ?? throw new InvalidOperationException("The authenticated user has no display name.");
    }

    private static void MapInteraction(RouteGroupBuilder group, string pattern, PostInteraction interaction, bool isPost)
    {
        Delegate handler = (Guid id, InteractWithPost interact, CancellationToken ct) => interact.HandleAsync(id, interaction, ct);

        var endpoint = isPost ? group.MapPost(pattern, handler) : group.MapDelete(pattern, handler);
        endpoint.WithName($"{interaction}Post").ProducesProblem(StatusCodes.Status404NotFound);
    }
}
