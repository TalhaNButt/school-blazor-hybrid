using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyHybridApp2.Domain.TeacherProfiles;
using MyHybridApp2.Infrastructure.Persistence;
using MyHybridApp2.Contracts.TeacherProfiles;

namespace MyHybridApp2.Api.IntegrationTests;

public sealed class TeacherProfileEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task TeacherProfile_ReturnsOnlyTheAuthenticatedTeachersDetails()
    {
        var subject = $"teacher-{Guid.NewGuid():N}";
        await AddProfileAsync(subject);

        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Subject", subject);

        var response = await client.GetAsync(
            "/api/me/teacher-profile",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(
            new TeacherProfileResponse(
                "Ada",
                "Lovelace",
                "Byron",
                "Female",
                "O-",
                new DateOnly(1815, 12, 10),
                "+1 555 0100",
                "ada@example.test",
                "University of London",
                "Mathematics",
                "8 years"),
            await response.Content.ReadFromJsonAsync<TeacherProfileResponse>(
                TestContext.Current.CancellationToken));

        using var otherClient = factory.CreateClient();
        otherClient.DefaultRequestHeaders.Add("X-Test-Subject", $"other-{Guid.NewGuid():N}");
        var otherResponse = await otherClient.GetAsync(
            "/api/me/teacher-profile",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, otherResponse.StatusCode);
    }

    [Fact]
    public async Task TeacherProfile_RequiresTeacherRole()
    {
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Role", "student");

        var response = await client.GetAsync(
            "/api/me/teacher-profile",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private async Task AddProfileAsync(string subject)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.TeacherProfiles.Add(TeacherProfile.Create(
            subject,
            "Ada",
            "Byron",
            "Lovelace",
            "Female",
            "O-",
            new DateOnly(1815, 12, 10),
            "+1 555 0100",
            "ada@example.test",
            "University of London",
            "Mathematics",
            "8 years"));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }
}
