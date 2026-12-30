using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using MyHybridApp2.Application.Abstractions;
using MyHybridApp2.Application.Schools;
using MyHybridApp2.Api.Infrastructure;
using MyHybridApp2.Contracts.Schools;

namespace MyHybridApp2.Api.Endpoints;

internal static class ParentChildEndpoints
{
    public static IEndpointRouteBuilder MapParentChildEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/me/children", async Task<Results<
            Ok<IReadOnlyList<ParentChildResponse>>,
            UnauthorizedHttpResult>> (
                ClaimsPrincipal user,
                HttpResponse response,
                IParentChildService children,
                CancellationToken cancellationToken) =>
        {
            var subject = user.FindFirstValue("sub");
            if (string.IsNullOrWhiteSpace(subject))
            {
                return TypedResults.Unauthorized();
            }

            var result = await children.GetChildrenAsync(subject, cancellationToken);
            response.Headers.CacheControl = "private, no-store";
            return TypedResults.Ok(result);
        })
            .WithTags("Parent portal")
            .WithName("GetCurrentParentChildren")
            .WithSummary("Get children associated with the signed-in parent")
            .Produces<IReadOnlyList<ParentChildResponse>>()
            .Produces(StatusCodes.Status401Unauthorized)
            .RequireAuthorization("Parent");

        app.MapGet("/api/me/children/{studentId:guid}", async Task<Results<
            Ok<ParentChildProfileResponse>,
            NotFound,
            UnauthorizedHttpResult>> (
                Guid studentId,
                ClaimsPrincipal user,
                HttpResponse response,
                IParentChildService children,
                IParentProfileService parentProfiles,
                CancellationToken cancellationToken) =>
        {
            var subject = user.FindFirstValue("sub");
            if (string.IsNullOrWhiteSpace(subject))
            {
                return TypedResults.Unauthorized();
            }

            await parentProfiles.SyncNameAsync(
                subject,
                IdentityDisplayName.Get(user),
                cancellationToken);
            var result = await children.GetChildProfileAsync(subject, studentId, cancellationToken);
            if (result is null)
            {
                return TypedResults.NotFound();
            }

            response.Headers.CacheControl = "private, no-store";
            return TypedResults.Ok(result);
        })
            .WithTags("Parent portal")
            .WithName("GetCurrentParentChildProfile")
            .WithSummary("Get a child profile associated with the signed-in parent")
            .Produces<ParentChildProfileResponse>()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status404NotFound)
            .RequireAuthorization("Parent");

        app.MapGet("/api/me/children/{studentId:guid}/avatar", async Task<Results<
            FileStreamHttpResult,
            NotFound,
            UnauthorizedHttpResult>> (
                Guid studentId,
                ClaimsPrincipal user,
                HttpResponse response,
                IParentChildService children,
                IChildAvatarStorage avatars,
                CancellationToken cancellationToken) =>
        {
            var subject = user.FindFirstValue("sub");
            if (string.IsNullOrWhiteSpace(subject))
            {
                return TypedResults.Unauthorized();
            }

            var storageKey = await children.GetChildAvatarStorageKeyAsync(subject, studentId, cancellationToken);
            if (storageKey is null)
            {
                return TypedResults.NotFound();
            }

            var avatar = await avatars.OpenReadAsync(storageKey, cancellationToken);
            if (avatar is null)
            {
                return TypedResults.NotFound();
            }

            response.Headers.CacheControl = "private, no-store";
            response.Headers.XContentTypeOptions = "nosniff";
            return TypedResults.File(avatar.Content, avatar.ContentType);
        })
            .WithTags("Parent portal")
            .WithName("GetCurrentParentChildAvatar")
            .WithSummary("Get an avatar for a child associated with the signed-in parent")
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status404NotFound)
            .RequireAuthorization("Parent");

        return app;
    }
}
