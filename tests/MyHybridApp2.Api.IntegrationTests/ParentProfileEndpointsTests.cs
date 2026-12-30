using System.Net;
using System.Net.Http.Json;
using MyHybridApp2.Contracts.Schools;

namespace MyHybridApp2.Api.IntegrationTests;

public sealed class ParentProfileEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task ParentProfile_UsesKeycloakNameAndStoresContactDetailsPerOwner()
    {
        var subject = $"parent-profile-{Guid.NewGuid():N}";
        using var parentClient = CreateParentClient(subject);

        var initial = await parentClient.GetAsync(
            "/api/me/parent-profile",
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, initial.StatusCode);
        var initialProfile = await initial.Content.ReadFromJsonAsync<ParentProfileResponse>(
            TestContext.Current.CancellationToken);
        Assert.Equal("Keycloak Parent", initialProfile?.Name);

        var create = await parentClient.PutAsJsonAsync(
            "/api/me/parent-profile",
            new UpdateParentProfileRequest("+1 555-0101", "alex@example.test"),
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, create.StatusCode);
        Assert.Equal("private, no-store", create.Headers.CacheControl?.ToString());

        using var otherParentClient = CreateParentClient($"other-{Guid.NewGuid():N}", "Other");
        var otherParentProfile = await otherParentClient.GetAsync(
            "/api/me/parent-profile",
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, otherParentProfile.StatusCode);
        var otherProfile = await otherParentProfile.Content.ReadFromJsonAsync<ParentProfileResponse>(
            TestContext.Current.CancellationToken);
        Assert.Equal("Other Parent", otherProfile?.Name);
        Assert.Null(otherProfile?.PhoneNumber);

        var update = await parentClient.PutAsJsonAsync(
            "/api/me/parent-profile",
            new UpdateParentProfileRequest(null, "updated@example.test"),
            TestContext.Current.CancellationToken);
        var profile = await update.Content.ReadFromJsonAsync<ParentProfileResponse>(
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        Assert.NotNull(profile);
        Assert.Equal("Keycloak Parent", profile.Name);
        Assert.Null(profile.PhoneNumber);
        Assert.Equal("updated@example.test", profile.Email);
    }

    [Fact]
    public async Task ParentProfile_RejectsInvalidContactDetails()
    {
        using var parentClient = CreateParentClient($"invalid-parent-{Guid.NewGuid():N}");

        var response = await parentClient.PutAsJsonAsync(
            "/api/me/parent-profile",
            new UpdateParentProfileRequest(null, "not-an-email"),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private HttpClient CreateParentClient(string subject, string givenName = "Keycloak")
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Subject", subject);
        client.DefaultRequestHeaders.Add("X-Test-Role", "parent");
        client.DefaultRequestHeaders.Add("X-Test-Given-Name", givenName);
        client.DefaultRequestHeaders.Add("X-Test-Family-Name", "Parent");
        return client;
    }
}
