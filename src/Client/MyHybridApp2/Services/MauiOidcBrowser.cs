using Duende.IdentityModel.OidcClient.Browser;
using Microsoft.Maui.Authentication;

namespace MyHybridApp2.Services;

public sealed class MauiOidcBrowser : Duende.IdentityModel.OidcClient.Browser.IBrowser
{
    public async Task<BrowserResult> InvokeAsync(
        BrowserOptions options,
        CancellationToken cancellationToken = default)
    {
#if WINDOWS
        throw new PlatformNotSupportedException(
            "MAUI WebAuthenticator sign-in is not supported on Windows. Use a supported native target.");
#else
        try
        {
            var result = await WebAuthenticator.Default.AuthenticateAsync(
                new Uri(options.StartUrl),
                new Uri(options.EndUrl),
                cancellationToken);

            var query = string.Join(
                "&",
                result.Properties.Select(property =>
                    $"{Uri.EscapeDataString(property.Key)}={Uri.EscapeDataString(property.Value ?? string.Empty)}"));
            var response = new UriBuilder(options.EndUrl) { Query = query }.Uri;

            return new BrowserResult
            {
                ResultType = BrowserResultType.Success,
                Response = response.ToString()
            };
        }
        catch (TaskCanceledException)
        {
            return new BrowserResult
            {
                ResultType = BrowserResultType.UserCancel,
                Response = string.Empty
            };
        }
#endif
    }
}
