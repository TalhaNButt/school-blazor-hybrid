using System.Net;
using System.Net.Http.Headers;

namespace MyHybridApp2.UI.Services;

public sealed class ApiUserAvatarService(HttpClient httpClient) : IUserAvatarService
{
    public const long MaxAvatarSizeBytes = AvatarImageRules.MaxSizeBytes;
    private const string AvatarPath = "api/me/avatar";

    public async Task<string?> GetCurrentAvatarDataUriAsync(CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.GetAsync(AvatarPath, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();

        var contentType = response.Content.Headers.ContentType?.MediaType
            ?? throw new InvalidOperationException("The avatar response has no content type.");
        if (!AvatarImageRules.IsSupportedContentType(contentType))
        {
            throw new InvalidOperationException("The avatar response has an unsupported content type.");
        }

        var content = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        if (content.Length > MaxAvatarSizeBytes)
        {
            throw new InvalidOperationException("The avatar response exceeded the allowed image size.");
        }

        return $"data:{contentType};base64,{Convert.ToBase64String(content)}";
    }

    public async Task UpdateCurrentAvatarAsync(
        Stream image,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        if (!AvatarImageRules.IsSupportedContentType(contentType))
        {
            throw new ArgumentException("Use a PNG, JPEG, or WebP image.", nameof(contentType));
        }

        using var content = new StreamContent(image);
        content.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        using var response = await httpClient.PutAsync(AvatarPath, content, cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}
