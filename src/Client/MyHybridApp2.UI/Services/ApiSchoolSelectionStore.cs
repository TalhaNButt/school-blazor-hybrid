using System.Net;
using System.Net.Http.Json;
using MyHybridApp2.Contracts.Schools;

namespace MyHybridApp2.UI.Services;

public sealed class ApiSchoolSelectionStore(HttpClient httpClient) : ISchoolSelectionStore
{
    public async Task<IReadOnlyList<SchoolSelectionResponse>> GetSchoolsAsync(
        CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.GetAsync("api/me/schools", cancellationToken);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<List<SchoolSelectionResponse>>(cancellationToken)
            ?? throw new InvalidOperationException("The assigned schools response was empty.");
    }

    public async Task<SchoolSectionsResponse?> GetSectionsAsync(
        string schoolId,
        CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.GetAsync(
            $"api/me/schools/{Uri.EscapeDataString(schoolId)}/sections",
            cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<SchoolSectionsResponse>(cancellationToken)
            ?? throw new InvalidOperationException("The assigned sections response was empty.");
    }
}
