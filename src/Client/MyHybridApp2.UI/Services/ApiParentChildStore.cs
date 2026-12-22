using System.Net;
using System.Net.Http.Json;
using MyHybridApp2.Contracts.Schools;

namespace MyHybridApp2.UI.Services;

public sealed class ApiParentChildStore(HttpClient httpClient) : IParentChildStore
{
    private const long MaximumAvatarSize = AvatarImageRules.MaxSizeBytes;
    private const string ChildAvatarPathPrefix = "api/me/children/";

    public async Task<IReadOnlyList<ParentChildResponse>> GetChildrenAsync(
        CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.GetAsync("api/me/children", cancellationToken);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<List<ParentChildResponse>>(cancellationToken)
            ?? throw new InvalidOperationException("The assigned children response was empty.");
    }

    public async Task<ParentChildProfileResponse?> GetChildProfileAsync(
        Guid childId,
        CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.GetAsync(
            $"api/me/children/{Uri.EscapeDataString(childId.ToString())}",
            cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<ParentChildProfileResponse>(cancellationToken)
            ?? throw new InvalidOperationException("The child profile response was empty.");
    }

    public async Task<string?> GetChildAvatarDataUriAsync(
        Guid childId,
        CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.GetAsync(
            $"{ChildAvatarPathPrefix}{childId:D}/avatar",
            cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();

        var contentType = response.Content.Headers.ContentType?.MediaType
            ?? throw new InvalidOperationException("The child avatar response has no content type.");
        if (!AvatarImageRules.IsSupportedContentType(contentType))
        {
            throw new InvalidOperationException("The child avatar response has an unsupported content type.");
        }

        if (response.Content.Headers.ContentLength > MaximumAvatarSize)
        {
            throw new InvalidOperationException("The child avatar response exceeded the allowed image size.");
        }

        var content = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        if (content.Length > MaximumAvatarSize)
        {
            throw new InvalidOperationException("The child avatar response exceeded the allowed image size.");
        }

        return $"data:{contentType};base64,{Convert.ToBase64String(content)}";
    }

}
