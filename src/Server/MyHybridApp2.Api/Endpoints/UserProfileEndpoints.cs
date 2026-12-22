using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using MyHybridApp2.Api.Infrastructure;
using MyHybridApp2.Application.TeacherProfiles;
using MyHybridApp2.Application.UserProfiles;
using MyHybridApp2.Contracts.TeacherProfiles;

namespace MyHybridApp2.Api.Endpoints;

internal static class UserProfileEndpoints
{
    public static IEndpointRouteBuilder MapUserProfileEndpoints(this IEndpointRouteBuilder app)
    {
        var currentUser = app.MapGroup("/api/me")
            .WithTags("Current user")
            .RequireAuthorization();

        currentUser.MapGet("/teacher-profile", async Task<Results<
            Ok<TeacherProfileResponse>,
            NotFound,
            UnauthorizedHttpResult>> (
                ClaimsPrincipal user,
                HttpResponse response,
                ITeacherProfileService profiles,
                CancellationToken cancellationToken) =>
        {
            var subject = user.FindFirstValue("sub");
            if (string.IsNullOrWhiteSpace(subject))
            {
                return TypedResults.Unauthorized();
            }

            var profile = await profiles.GetAsync(subject, cancellationToken);
            if (profile is null)
            {
                return TypedResults.NotFound();
            }

            response.Headers.CacheControl = "private, no-store";
            return TypedResults.Ok(profile);
        })
            .WithName("GetCurrentTeacherProfile")
            .WithSummary("Get the signed-in teacher's profile")
            .WithDescription("Returns read-only teacher details associated with the authenticated Keycloak subject.")
            .Produces<TeacherProfileResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .RequireAuthorization("Teacher");

        currentUser.MapGet("/avatar", async (
            ClaimsPrincipal user,
            HttpResponse response,
            IUserProfileService profiles,
            CancellationToken cancellationToken) =>
        {
            var subject = user.FindFirstValue("sub");
            if (string.IsNullOrWhiteSpace(subject))
            {
                return Results.Unauthorized();
            }

            var avatar = await profiles.GetAvatarAsync(subject, cancellationToken);
            if (avatar is null)
            {
                return Results.NotFound();
            }

            response.Headers.CacheControl = "private, no-store";
            return Results.File(avatar.Content, avatar.ContentType);
        })
            .WithName("GetCurrentUserAvatar")
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        currentUser.MapPut("/avatar", async (
            HttpRequest request,
            ClaimsPrincipal user,
            IUserProfileService profiles,
            CancellationToken cancellationToken) =>
        {
            var subject = user.FindFirstValue("sub");
            if (string.IsNullOrWhiteSpace(subject))
            {
                return Results.Unauthorized();
            }

            var contentType = request.ContentType?.Split(';', 2)[0].Trim().ToLowerInvariant();
            if (!AvatarImageValidator.IsSupportedContentType(contentType))
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Unsupported avatar image type.",
                    detail: "Use a PNG, JPEG, or WebP image.");
            }

            if (request.ContentLength > AvatarImageValidator.MaxSizeBytes)
            {
                return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);
            }

            var image = await AvatarImageValidator.ReadLimitedAsync(request.Body, cancellationToken);
            if (image is null)
            {
                return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);
            }

            if (image.Length == 0 || !AvatarImageValidator.MatchesImageSignature(image, contentType!))
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid avatar image.",
                    detail: "The image contents do not match the declared PNG, JPEG, or WebP type.");
            }

            await profiles.SaveAvatarAsync(subject, image, contentType!, cancellationToken);
            return Results.NoContent();
        })
            .WithName("UpdateCurrentUserAvatar")
            .Accepts<byte[]>("image/png", "image/jpeg", "image/webp")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status413PayloadTooLarge);

        return app;
    }
}
