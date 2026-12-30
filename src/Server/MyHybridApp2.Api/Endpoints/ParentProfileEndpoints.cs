using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using MyHybridApp2.Api.Infrastructure;
using MyHybridApp2.Application.Schools;
using MyHybridApp2.Contracts.Schools;

namespace MyHybridApp2.Api.Endpoints;

internal static class ParentProfileEndpoints
{
    public static IEndpointRouteBuilder MapParentProfileEndpoints(this IEndpointRouteBuilder app)
    {
        var parentProfile = app.MapGroup("/api/me/parent-profile")
            .WithTags("Parent portal")
            .RequireAuthorization("Parent");

        parentProfile.MapGet("/", async Task<Results<
            Ok<ParentProfileResponse>,
            NotFound,
            UnauthorizedHttpResult>> (
                ClaimsPrincipal user,
                HttpResponse response,
                IParentProfileService profiles,
                CancellationToken cancellationToken) =>
        {
            var subject = user.FindFirstValue("sub");
            if (string.IsNullOrWhiteSpace(subject))
            {
                return TypedResults.Unauthorized();
            }

            await profiles.SyncNameAsync(subject, IdentityDisplayName.Get(user), cancellationToken);
            var profile = await profiles.GetAsync(subject, cancellationToken);
            if (profile is null)
            {
                return TypedResults.NotFound();
            }

            response.Headers.CacheControl = "private, no-store";
            return TypedResults.Ok(profile);
        })
            .WithName("GetCurrentParentProfile")
            .WithSummary("Get the signed-in parent's profile details")
            .Produces<ParentProfileResponse>()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status404NotFound);

        parentProfile.MapPut("/", async Task<Results<
            Ok<ParentProfileResponse>,
            UnauthorizedHttpResult>> (
                UpdateParentProfileRequest request,
                ClaimsPrincipal user,
                HttpResponse response,
                IParentProfileService profiles,
                CancellationToken cancellationToken) =>
        {
            var subject = user.FindFirstValue("sub");
            if (string.IsNullOrWhiteSpace(subject))
            {
                return TypedResults.Unauthorized();
            }

            var profile = await profiles.UpdateContactDetailsAsync(
                subject,
                IdentityDisplayName.Get(user),
                request,
                cancellationToken);
            response.Headers.CacheControl = "private, no-store";
            return TypedResults.Ok(profile);
        })
            .WithName("UpdateCurrentParentProfile")
            .WithSummary("Create or update the signed-in parent's profile details")
            .Produces<ParentProfileResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest);

        return app;
    }
}
