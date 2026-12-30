using System.Security.Claims;

namespace MyHybridApp2.Api.Infrastructure;

internal static class IdentityDisplayName
{
    public static string Get(ClaimsPrincipal user)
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
}
