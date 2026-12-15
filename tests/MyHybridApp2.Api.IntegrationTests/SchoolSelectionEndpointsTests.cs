using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyHybridApp2.Contracts.Schools;
using MyHybridApp2.Domain.Schools;
using MyHybridApp2.Infrastructure.Persistence;

namespace MyHybridApp2.Api.IntegrationTests;

public sealed class SchoolSelectionEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task SchoolsAndSections_ReturnOnlyAssignmentsForAuthenticatedUser()
    {
        var subject = $"school-user-{Guid.NewGuid():N}";
        var otherSubject = $"other-user-{Guid.NewGuid():N}";
        const string schoolCode = "assigned-school";
        const string otherSchoolCode = "unassigned-school";
        const string sectionCode = "assigned-section";
        await AddAssignmentsAsync(subject, otherSubject, schoolCode, otherSchoolCode, sectionCode);

        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Subject", subject);

        var schoolsResponse = await client.GetAsync(
            "/api/me/schools",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, schoolsResponse.StatusCode);
        Assert.Equal(
            [new SchoolSelectionResponse(schoolCode, "Assigned School", "https://example.test/school.png")],
            await schoolsResponse.Content.ReadFromJsonAsync<List<SchoolSelectionResponse>>(
                TestContext.Current.CancellationToken));

        var sectionsResponse = await client.GetAsync(
            $"/api/me/schools/{schoolCode}/sections",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, sectionsResponse.StatusCode);
        var sections = await sectionsResponse.Content.ReadFromJsonAsync<SchoolSectionsResponse>(
            TestContext.Current.CancellationToken);
        Assert.NotNull(sections);
        Assert.Equal(schoolCode, sections.SchoolId);
        Assert.Equal("Assigned School", sections.SchoolName);
        Assert.Equal(
            [new SectionSelectionResponse(sectionCode, "Assigned Section", "https://example.test/section.png")],
            sections.Sections);

        var unassignedResponse = await client.GetAsync(
            $"/api/me/schools/{otherSchoolCode}/sections",
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, unassignedResponse.StatusCode);
    }

    [Fact]
    public async Task Schools_ReturnsOnlyTheCurrentUsersAssignedSchools()
    {
        var subject = $"school-user-{Guid.NewGuid():N}";
        var otherSubject = $"other-user-{Guid.NewGuid():N}";
        const string schoolCode = "private-school";
        var otherSchoolCode = $"another-{Guid.NewGuid():N}";
        await AddAssignmentsAsync(subject, otherSubject, schoolCode, otherSchoolCode, "private-section");

        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Subject", otherSubject);

        var response = await client.GetAsync("/api/me/schools", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(
            [new SchoolSelectionResponse(otherSchoolCode, "Other School", "https://example.test/other.png")],
            await response.Content.ReadFromJsonAsync<List<SchoolSelectionResponse>>(
                TestContext.Current.CancellationToken));
    }

    private async Task AddAssignmentsAsync(
        string subject,
        string otherSubject,
        string schoolCode,
        string otherSchoolCode,
        string sectionCode)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var school = School.Create(schoolCode, "Assigned School", "https://example.test/school.png");
        var otherSchool = School.Create(otherSchoolCode, "Other School", "https://example.test/other.png");
        var section = Section.Create(school.Id, sectionCode, "Assigned Section", "https://example.test/section.png");

        db.Schools.AddRange(school, otherSchool);
        db.Sections.Add(section);
        db.UserSchoolAssignments.AddRange(
            UserSchoolAssignment.Create(subject, school.Id),
            UserSchoolAssignment.Create(otherSubject, otherSchool.Id));
        db.UserSectionAssignments.Add(UserSectionAssignment.Create(subject, section.Id));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }
}
