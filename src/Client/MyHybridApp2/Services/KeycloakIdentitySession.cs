using System.Globalization;
using Duende.IdentityModel.OidcClient;
using Microsoft.Maui.Storage;
using MyHybridApp2.UI.Services;

namespace MyHybridApp2.Services;

public sealed class KeycloakIdentitySession : IIdentitySession, IDisposable
{
    private const string AccessTokenKey = "keycloak_access_token";
    private const string RefreshTokenKey = "keycloak_refresh_token";
    private const string IdentityTokenKey = "keycloak_identity_token";
    private const string AccessTokenExpirationKey = "keycloak_access_token_expiration";
    private static readonly TimeSpan RefreshBeforeExpiry = TimeSpan.FromMinutes(1);

    private readonly OidcClient _oidcClient;
    private readonly SemaphoreSlim _tokenLock = new(1, 1);

    public KeycloakIdentitySession(KeycloakClientOptions options)
    {
        _oidcClient = new OidcClient(new OidcClientOptions
        {
            Authority = options.Authority.ToString().TrimEnd('/'),
            ClientId = options.ClientId,
            RedirectUri = options.RedirectUri,
            PostLogoutRedirectUri = options.RedirectUri,
            Scope = "openid profile email",
            Policy = new Policy
            {
                Discovery =
                {
                    RequireHttps = options.Authority.Scheme == Uri.UriSchemeHttps
                }
            },
            Browser = new MauiOidcBrowser()
        });
    }

    public async Task SignInAsync(CancellationToken cancellationToken = default)
    {
        var result = await _oidcClient.LoginAsync(cancellationToken: cancellationToken);
        if (result.IsError)
        {
            throw new InvalidOperationException($"Keycloak sign-in failed: {result.Error}");
        }

        await SaveTokensAsync(
            result.AccessToken,
            result.RefreshToken,
            result.IdentityToken,
            result.AccessTokenExpiration);
    }

    public async Task<string?> GetAccessTokenAsync(CancellationToken cancellationToken = default)
    {
        await _tokenLock.WaitAsync(cancellationToken);
        try
        {
            var accessToken = await SecureStorage.Default.GetAsync(AccessTokenKey);
            if (string.IsNullOrWhiteSpace(accessToken))
            {
                return null;
            }

            var expirationValue = await SecureStorage.Default.GetAsync(AccessTokenExpirationKey);
            if (DateTimeOffset.TryParse(
                    expirationValue,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind,
                    out var expiresAt) &&
                expiresAt > DateTimeOffset.UtcNow.Add(RefreshBeforeExpiry))
            {
                return accessToken;
            }

            var refreshToken = await SecureStorage.Default.GetAsync(RefreshTokenKey);
            if (string.IsNullOrWhiteSpace(refreshToken))
            {
                ClearTokens();
                return null;
            }

            var result = await _oidcClient.RefreshTokenAsync(
                refreshToken,
                cancellationToken: cancellationToken);
            if (result.IsError || string.IsNullOrWhiteSpace(result.AccessToken))
            {
                ClearTokens();
                throw new InvalidOperationException(
                    $"Keycloak could not refresh the sign-in session: {result.Error ?? "no access token returned"}");
            }

            var updatedRefreshToken = string.IsNullOrWhiteSpace(result.RefreshToken)
                ? refreshToken
                : result.RefreshToken;
            var identityToken = await SecureStorage.Default.GetAsync(IdentityTokenKey);
            await SaveTokensAsync(
                result.AccessToken,
                updatedRefreshToken,
                identityToken,
                result.AccessTokenExpiration);

            return result.AccessToken;
        }
        finally
        {
            _tokenLock.Release();
        }
    }

    public async Task SignOutAsync(CancellationToken cancellationToken = default)
    {
        var identityToken = await SecureStorage.Default.GetAsync(IdentityTokenKey);
        ClearTokens();

        if (string.IsNullOrWhiteSpace(identityToken))
        {
            return;
        }

        var result = await _oidcClient.LogoutAsync(
            new LogoutRequest { IdTokenHint = identityToken },
            cancellationToken);
        if (result.IsError)
        {
            throw new InvalidOperationException($"Keycloak sign-out failed: {result.Error}");
        }
    }

    private static async Task SaveTokensAsync(
        string accessToken,
        string? refreshToken,
        string? identityToken,
        DateTimeOffset expiration)
    {
        await SecureStorage.Default.SetAsync(AccessTokenKey, accessToken);
        await SecureStorage.Default.SetAsync(AccessTokenExpirationKey, expiration.ToString("O"));

        if (!string.IsNullOrWhiteSpace(refreshToken))
        {
            await SecureStorage.Default.SetAsync(RefreshTokenKey, refreshToken);
        }
        else
        {
            SecureStorage.Default.Remove(RefreshTokenKey);
        }

        if (!string.IsNullOrWhiteSpace(identityToken))
        {
            await SecureStorage.Default.SetAsync(IdentityTokenKey, identityToken);
        }
        else
        {
            SecureStorage.Default.Remove(IdentityTokenKey);
        }
    }

    private static void ClearTokens()
    {
        SecureStorage.Default.Remove(AccessTokenKey);
        SecureStorage.Default.Remove(RefreshTokenKey);
        SecureStorage.Default.Remove(IdentityTokenKey);
        SecureStorage.Default.Remove(AccessTokenExpirationKey);
    }

    public void Dispose() => _tokenLock.Dispose();
}
