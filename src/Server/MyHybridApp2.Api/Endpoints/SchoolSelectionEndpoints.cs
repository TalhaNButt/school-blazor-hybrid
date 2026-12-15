using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using MyHybridApp2.Application.Schools;
using MyHybridApp2.Contracts.Schools;

namespace MyHybridApp2.Api.Endpoints;

internal static class SchoolSelectionEndpoints
{
    public static IEndpointRouteBuilder MapSchoolSelectionEndpoints(this IEndpointRouteBuilder app)
    {
        var currentUser = app.MapGroup("/api/me")
            .WithTags("School selection")
            .RequireAuthorization("Teacher");

        currentUser.MapGet("/schools", async Task<Results<
            Ok<IReadOnlyList<SchoolSelectionResponse>>,
            UnauthorizedHttpResult>> (
                ClaimsPrincipal user,
                HttpResponse response,
                ISchoolSelectionService schools,
                CancellationToken cancellationToken) =>
        {
            var subject = user.FindFirstValue("sub");
            if (string.IsNullOrWhiteSpace(subject))
            {
                return TypedResults.Unauthorized();
            }

            var result = await schools.GetSchoolsAsync(subject, cancellationToken);
            response.Headers.CacheControl = "private, no-store";
            return TypedResults.Ok(result);
        })
            .WithName("GetCurrentUserSchools")
            .WithSummary("Get schools assigned to the signed-in user")
            .Produces<IReadOnlyList<SchoolSelectionResponse>>()
            .Produces(StatusCodes.Status401Unauthorized);

        currentUser.MapGet("/schools/{schoolCode}/sections", async Task<Results<
            Ok<SchoolSectionsResponse>,
            NotFound,
            UnauthorizedHttpResult>> (
                string schoolCode,
                ClaimsPrincipal user,
                HttpResponse response,
                ISchoolSelectionService schools,
                CancellationToken cancellationToken) =>
        {
            var subject = user.FindFirstValue("sub");
            if (string.IsNullOrWhiteSpace(subject))
            {
                return TypedResults.Unauthorized();
            }

            var result = await schools.GetSectionsAsync(subject, schoolCode, cancellationToken);
            if (result is null)
            {
                return TypedResults.NotFound();
            }

            response.Headers.CacheControl = "private, no-store";
            return TypedResults.Ok(result);
        })
            .WithName("GetCurrentUserSchoolSections")
            .WithSummary("Get sections assigned to the signed-in user for an assigned school")
            .Produces<SchoolSectionsResponse>()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status404NotFound);

        return app;
    }
}
