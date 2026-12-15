using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MyHybridApp2.Application.Abstractions;
using MyHybridApp2.Application.Common;
using MyHybridApp2.Application.UserProfiles;
using MyHybridApp2.Domain.Posts;
using MyHybridApp2.Shared.Posts;

namespace MyHybridApp2.Application.Posts;

public sealed class GetPostComments(IAppDbContext db)
{
    public async Task<IReadOnlyList<PostCommentResponse>> HandleAsync(Guid postId, CancellationToken cancellationToken)
    {
        if (!await db.Posts.AnyAsync(post => post.Id == postId, cancellationToken))
        {
            throw new NotFoundException(nameof(Post), postId);
        }

        var comments = await db.PostComments
            .AsNoTracking()
            .Where(comment => comment.PostId == postId)
            .OrderBy(comment => comment.CreatedAt)
            .ToListAsync(cancellationToken);

        return comments.Select(comment => comment.ToResponse()).ToList();
    }
}

public sealed class GetPostCommentById(IAppDbContext db)
{
    public async Task<PostCommentResponse> HandleAsync(Guid postId, Guid commentId, CancellationToken cancellationToken)
    {
        var comment = await db.PostComments
            .AsNoTracking()
            .Where(comment => comment.PostId == postId && comment.Id == commentId)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(nameof(PostComment), commentId);

        return comment.ToResponse();
    }
}

public sealed class CreatePostComment(
    IAppDbContext db,
    IValidator<CreatePostCommentRequest> validator,
    TimeProvider timeProvider)
{
    public async Task<PostCommentResponse> HandleAsync(
        Guid postId,
        CreatePostCommentRequest request,
        string authorName,
        UserAvatar? authorAvatar,
        CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);

        if (!await db.Posts.AnyAsync(post => post.Id == postId, cancellationToken))
        {
            throw new NotFoundException(nameof(Post), postId);
        }

        var comment = PostComment.Create(
            postId,
            authorName,
            authorAvatar?.Content,
            authorAvatar?.ContentType,
            request.Content,
            timeProvider.GetUtcNow());

        db.PostComments.Add(comment);
        await db.SaveChangesAsync(cancellationToken);

        return comment.ToResponse();
    }
}

public sealed class CreatePostCommentRequestValidator : AbstractValidator<CreatePostCommentRequest>
{
    public CreatePostCommentRequestValidator()
    {
        RuleFor(request => request.Content)
            .NotEmpty()
            .MaximumLength(PostComment.ContentMaxLength);
    }
}

internal static class PostCommentMappings
{
    public static PostCommentResponse ToResponse(this PostComment comment) => new(
        comment.Id,
        comment.PostId,
        comment.AuthorName,
        comment.Content,
        comment.CreatedAt,
        comment.AuthorAvatar is null || comment.AuthorAvatarContentType is null
            ? null
            : $"data:{comment.AuthorAvatarContentType};base64,{Convert.ToBase64String(comment.AuthorAvatar)}");
}
