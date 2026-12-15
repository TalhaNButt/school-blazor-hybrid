using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

namespace MyHybridApp2.UI.Services;

public sealed class AuthenticationService(
    IIdentitySession identitySession,
    NavigationManager navigationManager) : AuthenticationStateProvider, IAuthenticationService
{
    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var accessToken = await identitySession.GetAccessTokenAsync();
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));
        }

        var claims = GetClaims(accessToken);
        var identity = new ClaimsIdentity(
            claims,
            authenticationType: "keycloak",
            nameType: "preferred_username",
            roleType: "roles");
        return new AuthenticationState(new ClaimsPrincipal(identity));
    }

    public async Task LoginAsync()
    {
        await identitySession.SignInAsync();
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    public async Task LogoutAsync()
    {
        try
        {
            await identitySession.SignOutAsync();
        }
        finally
        {
            NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
        }
    }

    public async Task NavigateToHomeAsync()
    {
        var user = (await GetAuthenticationStateAsync()).User;
        var route = user.IsInRole("teacher")
            ? "/school-selection"
            : user.IsInRole("parent")
                ? "/children-selection"
                : "/home";

        navigationManager.NavigateTo(route);
    }

    public void NavigateToLogin() => navigationManager.NavigateTo("/login");

    private static List<Claim> GetClaims(string accessToken)
    {
        var parts = accessToken.Split('.');
        if (parts.Length < 2)
        {
            throw new InvalidOperationException("The identity provider returned an invalid access token.");
        }

        var payload = parts[1].Replace('-', '+').Replace('_', '/');
        payload = payload.PadRight(payload.Length + ((4 - payload.Length % 4) % 4), '=');
        using var document = JsonDocument.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(payload)));
        var claims = new List<Claim>();

        foreach (var property in document.RootElement.EnumerateObject())
        {
            if (property.Value.ValueKind == JsonValueKind.String)
            {
                claims.Add(new Claim(property.Name, property.Value.GetString()!));
            }
            else if (property.Value.ValueKind == JsonValueKind.Array)
            {
                claims.AddRange(property.Value.EnumerateArray()
                    .Where(value => value.ValueKind == JsonValueKind.String)
                    .Select(value => new Claim(property.Name, value.GetString()!)));
            }
        }

        if (claims.All(claim => claim.Type != "roles") &&
            document.RootElement.TryGetProperty("realm_access", out var realmAccess) &&
            realmAccess.ValueKind == JsonValueKind.Object &&
            realmAccess.TryGetProperty("roles", out var realmRoles) &&
            realmRoles.ValueKind == JsonValueKind.Array)
        {
            claims.AddRange(realmRoles.EnumerateArray()
                .Where(role => role.ValueKind == JsonValueKind.String)
                .Select(role => new Claim("roles", role.GetString()!)));
        }

        return claims;
    }
}
