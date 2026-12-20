using Duende.IdentityModel.OidcClient.Browser;
#if WINDOWS
using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.Maui.ApplicationModel;
#else
using Microsoft.Maui.Authentication;
#endif

namespace MyHybridApp2.Services;

public sealed class MauiOidcBrowser : Duende.IdentityModel.OidcClient.Browser.IBrowser
{
    public Task<BrowserResult> InvokeAsync(
        BrowserOptions options,
        CancellationToken cancellationToken = default)
    {
#if WINDOWS
        return InvokeWithLoopbackAsync(options, cancellationToken);
#else
        return InvokeWithWebAuthenticatorAsync(options, cancellationToken);
#endif
    }

#if WINDOWS
    // MAUI WebAuthenticator does not support Windows, so Windows uses the RFC 8252 loopback flow:
    // open the system browser and receive Keycloak's redirect on http://127.0.0.1:<port>/callback.
    // A raw TcpListener avoids HttpListener's http.sys URL reservation (no admin rights needed).
    private static async Task<BrowserResult> InvokeWithLoopbackAsync(
        BrowserOptions options,
        CancellationToken cancellationToken)
    {
        var endUrl = new Uri(options.EndUrl);
        if (endUrl.Scheme != Uri.UriSchemeHttp || !endUrl.IsLoopback)
        {
            throw new InvalidOperationException(
                $"Windows sign-in needs an http://127.0.0.1 redirect URI, but got '{options.EndUrl}'.");
        }

        var listener = new TcpListener(IPAddress.Loopback, endUrl.Port);
        try
        {
            listener.Start();
        }
        catch (SocketException ex)
        {
            return new BrowserResult
            {
                ResultType = BrowserResultType.UnknownError,
                Error = $"Could not listen on port {endUrl.Port} for the sign-in callback. Is another app using it? {ex.Message}",
                Response = string.Empty
            };
        }

        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        stop.CancelAfter(options.Timeout);
        var callback = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);

        try
        {
            _ = AcceptConnectionsAsync(listener, endUrl, callback, stop.Token);

            await MainThread.InvokeOnMainThreadAsync(
                () => Launcher.Default.OpenAsync(new Uri(options.StartUrl)));

            var response = await callback.Task.WaitAsync(stop.Token);
            return new BrowserResult
            {
                ResultType = BrowserResultType.Success,
                Response = response
            };
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new BrowserResult
            {
                ResultType = BrowserResultType.Timeout,
                Error = "Sign-in timed out waiting for the browser.",
                Response = string.Empty
            };
        }
        catch (OperationCanceledException)
        {
            return new BrowserResult
            {
                ResultType = BrowserResultType.UserCancel,
                Response = string.Empty
            };
        }
        finally
        {
            stop.Cancel();
            listener.Stop();
        }
    }

    private static async Task AcceptConnectionsAsync(
        TcpListener listener,
        Uri endUrl,
        TaskCompletionSource<string> callback,
        CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var client = await listener.AcceptTcpClientAsync(cancellationToken);
                // Handle each connection separately: browsers open speculative connections that send nothing.
                _ = HandleConnectionAsync(client, endUrl, callback, cancellationToken);
            }
        }
        catch (Exception) when (cancellationToken.IsCancellationRequested || !listener.Server.IsBound)
        {
            // The sign-in finished, was cancelled, or timed out.
        }
        catch (Exception ex)
        {
            callback.TrySetException(ex);
        }
    }

    private static async Task HandleConnectionAsync(
        TcpClient client,
        Uri endUrl,
        TaskCompletionSource<string> callback,
        CancellationToken cancellationToken)
    {
        using (client)
        {
            try
            {
                var stream = client.GetStream();
                using var reader = new StreamReader(stream, Encoding.ASCII, leaveOpen: true);

                // Request line, e.g. "GET /callback?code=...&state=... HTTP/1.1"
                var requestLine = await reader.ReadLineAsync(cancellationToken);
                if (string.IsNullOrEmpty(requestLine))
                {
                    return;
                }

                string? header;
                do
                {
                    header = await reader.ReadLineAsync(cancellationToken);
                }
                while (!string.IsNullOrEmpty(header));

                var parts = requestLine.Split(' ');
                var target = parts.Length >= 2 ? parts[1] : string.Empty;
                var path = target.Split('?', 2)[0];

                if (parts[0] == "GET" && string.Equals(path, endUrl.AbsolutePath, StringComparison.Ordinal))
                {
                    await WriteResponseAsync(stream, "200 OK", SuccessPage, cancellationToken);
                    callback.TrySetResult(endUrl.GetLeftPart(UriPartial.Authority) + target);
                }
                else
                {
                    await WriteResponseAsync(stream, "404 Not Found", string.Empty, cancellationToken);
                }
            }
            catch (Exception)
            {
                // A broken or abandoned browser connection must not fail the sign-in.
            }
        }
    }

    private static async Task WriteResponseAsync(
        NetworkStream stream,
        string status,
        string html,
        CancellationToken cancellationToken)
    {
        var body = Encoding.UTF8.GetBytes(html);
        var head = Encoding.ASCII.GetBytes(
            $"HTTP/1.1 {status}\r\n" +
            "Content-Type: text/html; charset=utf-8\r\n" +
            $"Content-Length: {body.Length}\r\n" +
            "Cache-Control: no-store\r\n" +
            "Connection: close\r\n\r\n");

        await stream.WriteAsync(head, cancellationToken);
        await stream.WriteAsync(body, cancellationToken);
        await stream.FlushAsync(cancellationToken);
    }

    private const string SuccessPage =
        "<!doctype html><html><head><meta charset=\"utf-8\"><title>School Connect</title></head>" +
        "<body style=\"font-family:Segoe UI,sans-serif;text-align:center;padding-top:15vh\">" +
        "<h2>You can close this tab</h2><p>Return to the School Connect app.</p></body></html>";
#else
    private static async Task<BrowserResult> InvokeWithWebAuthenticatorAsync(
        BrowserOptions options,
        CancellationToken cancellationToken)
    {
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
    }
#endif
}
