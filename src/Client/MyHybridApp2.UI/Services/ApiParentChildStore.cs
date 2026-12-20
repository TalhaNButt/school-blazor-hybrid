using System.Net.Http.Json;
using MyHybridApp2.Contracts.Schools;

namespace MyHybridApp2.UI.Services;

public sealed class ApiParentChildStore(HttpClient httpClient) : IParentChildStore
{
    public async Task<IReadOnlyList<ParentChildResponse>> GetChildrenAsync(
        CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.GetAsync("api/me/children", cancellationToken);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<List<ParentChildResponse>>(cancellationToken)
            ?? throw new InvalidOperationException("The assigned children response was empty.");
    }
}
