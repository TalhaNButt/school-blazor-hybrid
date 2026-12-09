using System.Net;
using System.Net.Http.Json;
using MyHybridApp2.Contracts.TeacherProfiles;

namespace MyHybridApp2.UI.Services;

public sealed class ApiTeacherProfileStore(HttpClient httpClient) : ITeacherProfileStore
{
    public async Task<TeacherProfileResponse?> GetCurrentAsync(CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.GetAsync("api/me/teacher-profile", cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<TeacherProfileResponse>(cancellationToken)
            ?? throw new InvalidOperationException("The teacher profile response was empty.");
    }
}
