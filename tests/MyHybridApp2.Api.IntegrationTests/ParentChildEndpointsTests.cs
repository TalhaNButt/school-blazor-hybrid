using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyHybridApp2.Contracts.Schools;
using MyHybridApp2.Domain.Schools;
using MyHybridApp2.Infrastructure.Persistence;

namespace MyHybridApp2.Api.IntegrationTests;

public sealed class ParentChildEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Children_ReturnOnlyChildrenAssignedToAuthenticatedParent()
    {
        var parentSubject = $"parent-{Guid.NewGuid():N}";
        var otherParentSubject = $"parent-{Guid.NewGuid():N}";
        var firstChildId = await AddChildrenAsync(parentSubject, otherParentSubject);

        using var parentClient = factory.CreateClient();
        parentClient.DefaultRequestHeaders.Add("X-Test-Subject", parentSubject);
        parentClient.DefaultRequestHeaders.Add("X-Test-Role", "parent");

        var response = await parentClient.GetAsync(
            "/api/me/children",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(
            [new ParentChildResponse(firstChildId, "First Child")],
            await response.Content.ReadFromJsonAsync<List<ParentChildResponse>>(
                TestContext.Current.CancellationToken));

        using var teacherClient = factory.CreateClient();
        teacherClient.DefaultRequestHeaders.Add("X-Test-Role", "teacher");
        var forbiddenResponse = await teacherClient.GetAsync(
            "/api/me/children",
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenResponse.StatusCode);
    }

    private async Task<Guid> AddChildrenAsync(string parentSubject, string otherParentSubject)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var school = School.Create(
            $"school-{Guid.NewGuid():N}",
            "Family School",
            "https://example.test/school.png");
        var section = Section.Create(
            school.Id,
            $"section-{Guid.NewGuid():N}",
            "Grade 4 Section A",
            "https://example.test/section.png");
        var firstChild = Student.Create(section.Id, "First Child", $"student-{Guid.NewGuid():N}");
        var secondChild = Student.Create(section.Id, "Second Child", $"student-{Guid.NewGuid():N}");
        db.Schools.Add(school);
        db.Sections.Add(section);
        db.Students.AddRange(firstChild, secondChild);
        db.ParentStudentAssignments.AddRange(
            ParentStudentAssignment.Create(parentSubject, firstChild.Id),
            ParentStudentAssignment.Create(otherParentSubject, secondChild.Id));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return firstChild.Id;
    }
}
