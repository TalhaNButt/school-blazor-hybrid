using FluentValidation;
using FluentValidation.Results;
using MyHybridApp2.Application.Abstractions;
using MyHybridApp2.Application.UserProfiles;
using MyHybridApp2.Domain.Posts;
using MyHybridApp2.Shared.Posts;

namespace MyHybridApp2.Application.Posts;

public sealed class CreatePost(IAppDbContext db, IValidator<CreatePostRequest> validator, TimeProvider timeProvider)
{
    public async Task<PostResponse> HandleAsync(
        CreatePostRequest request,
        string authorName,
        UserAvatar? authorAvatar,
        CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        ValidateAuthorName(authorName);

        var post = Post.Create(
            authorName,
            authorAvatar?.Content,
            authorAvatar?.ContentType,
            request.ContentText,
            request.MediaUrl,
            request.MediaType,
            timeProvider.GetUtcNow().UtcDateTime);

        db.Posts.Add(post);
        await db.SaveChangesAsync(cancellationToken);

        return post.ToResponse();
    }

    private static void ValidateAuthorName(string authorName)
    {
        if (string.IsNullOrWhiteSpace(authorName) || authorName.Trim().Length > Post.AuthorNameMaxLength)
        {
            throw new ValidationException(
            [
                new ValidationFailure(
                    nameof(PostResponse.AuthorName),
                    $"Author name is required and must be at most {Post.AuthorNameMaxLength} characters.")
            ]);
        }
    }
}

public sealed class CreatePostRequestValidator : AbstractValidator<CreatePostRequest>
{
    public CreatePostRequestValidator()
    {
        RuleFor(x => x.ContentText).MaximumLength(Post.ContentTextMaxLength);
        RuleFor(x => x)
            .Must(x => !string.IsNullOrWhiteSpace(x.ContentText) || !string.IsNullOrWhiteSpace(x.MediaUrl))
            .WithName("Post")
            .WithMessage("A post needs text or media.");
        RuleFor(x => x.MediaUrl)
            .Must(url => Uri.TryCreate(url, UriKind.Absolute, out _))
            .When(x => !string.IsNullOrWhiteSpace(x.MediaUrl))
            .WithMessage("Media URL must be an absolute URL.");
        RuleFor(x => x.MediaType)
            .NotEmpty()
            .When(x => !string.IsNullOrWhiteSpace(x.MediaUrl));
    }
}
