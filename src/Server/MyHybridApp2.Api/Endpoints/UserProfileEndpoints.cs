using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using MyHybridApp2.Application.TeacherProfiles;
using MyHybridApp2.Application.UserProfiles;
using MyHybridApp2.Contracts.TeacherProfiles;

namespace MyHybridApp2.Api.Endpoints;

internal static class UserProfileEndpoints
{
    private const int MaxAvatarSizeBytes = 2 * 1024 * 1024;
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] JpegSignature = [0xFF, 0xD8, 0xFF];
    private static readonly HashSet<string> SupportedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/png",
        "image/jpeg",
        "image/webp"
    };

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
            if (contentType is null || !SupportedContentTypes.Contains(contentType))
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Unsupported avatar image type.",
                    detail: "Use a PNG, JPEG, or WebP image.");
            }

            if (request.ContentLength > MaxAvatarSizeBytes)
            {
                return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);
            }

            var image = await ReadLimitedAsync(request.Body, cancellationToken);
            if (image is null)
            {
                return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);
            }

            if (image.Length == 0 || !MatchesImageSignature(image, contentType))
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid avatar image.",
                    detail: "The image contents do not match the declared PNG, JPEG, or WebP type.");
            }

            await profiles.SaveAvatarAsync(subject, image, contentType, cancellationToken);
            return Results.NoContent();
        })
            .WithName("UpdateCurrentUserAvatar")
            .Accepts<byte[]>("image/png", "image/jpeg", "image/webp")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status413PayloadTooLarge);

        return app;
    }

    private static async Task<byte[]?> ReadLimitedAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int bytesRead;
        while ((bytesRead = await stream.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (buffer.Length + bytesRead > MaxAvatarSizeBytes)
            {
                return null;
            }

            await buffer.WriteAsync(chunk.AsMemory(0, bytesRead), cancellationToken);
        }

        return buffer.ToArray();
    }

    private static bool MatchesImageSignature(byte[] image, string contentType) =>
        contentType.ToLowerInvariant() switch
        {
            "image/png" => image.AsSpan().StartsWith(PngSignature),
            "image/jpeg" => image.AsSpan().StartsWith(JpegSignature),
            "image/webp" => image.Length >= 12
                && image.AsSpan(0, 4).SequenceEqual("RIFF"u8)
                && image.AsSpan(8, 4).SequenceEqual("WEBP"u8),
            _ => false
        };
}
