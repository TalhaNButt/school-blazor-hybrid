using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MyHybridApp2.Api.IntegrationTests;

internal sealed class TestAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (Request.Headers.ContainsKey("X-Test-Anonymous"))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var claims = new List<Claim>
        {
            new Claim("sub", Request.Headers["X-Test-Subject"].FirstOrDefault() ?? "integration-user"),
            new Claim("preferred_username", "integration.test"),
            new Claim("roles", Request.Headers["X-Test-Role"].FirstOrDefault() ?? "teacher")
        };
        AddOptionalClaim(claims, "given_name", "X-Test-Given-Name");
        AddOptionalClaim(claims, "family_name", "X-Test-Family-Name");
        if (!Request.Headers.ContainsKey("X-Test-Without-School"))
        {
            claims.Add(new Claim(
                "school_id",
                Request.Headers["X-Test-School"].FirstOrDefault() ?? "oakridge-school"));
        }
        var identity = new ClaimsIdentity(claims, Scheme.Name, "preferred_username", "roles");
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, Scheme.Name);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }

    private void AddOptionalClaim(List<Claim> claims, string claimType, string headerName)
    {
        var value = Request.Headers[headerName].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(value))
        {
            claims.Add(new Claim(claimType, value));
        }
    }
}
