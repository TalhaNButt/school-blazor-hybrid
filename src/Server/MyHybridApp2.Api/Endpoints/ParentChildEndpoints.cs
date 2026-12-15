using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using MyHybridApp2.Application.Schools;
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

        return app;
    }
}
