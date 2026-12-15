using MyHybridApp2.Application.Schools;
using MyHybridApp2.Contracts.Schools;
using MyHybridApp2.Domain.Schools;

namespace MyHybridApp2.Application.Tests.Schools;

public sealed class SchoolSelectionServiceTests
{
    [Fact]
    public async Task GetSchoolsAsync_ReturnsOnlySchoolsAssignedToTheUser()
    {
        await using var db = TestDbContext.Create();
        var assignedSchool = School.Create("assigned", "Assigned School", "https://example.test/assigned.png");
        var otherSchool = School.Create("other", "Other School", "https://example.test/other.png");
        db.Schools.AddRange(assignedSchool, otherSchool);
        db.UserSchoolAssignments.AddRange(
            UserSchoolAssignment.Create("user-1", assignedSchool.Id),
            UserSchoolAssignment.Create("user-2", otherSchool.Id));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await new SchoolSelectionService(db)
            .GetSchoolsAsync("user-1", TestContext.Current.CancellationToken);

        Assert.Equal(
            [new SchoolSelectionResponse("assigned", "Assigned School", "https://example.test/assigned.png")],
            result);
    }

    [Fact]
    public async Task GetSectionsAsync_ReturnsOnlyAssignedSectionsAndRejectsUnassignedSchools()
    {
        await using var db = TestDbContext.Create();
        var assignedSchool = School.Create("assigned", "Assigned School", "https://example.test/assigned.png");
        var otherSchool = School.Create("other", "Other School", "https://example.test/other.png");
        var assignedSection = Section.Create(
            assignedSchool.Id,
            "section-a",
            "Section A",
            "https://example.test/section-a.png");
        var otherSection = Section.Create(
            assignedSchool.Id,
            "section-b",
            "Section B",
            "https://example.test/section-b.png");
        db.Schools.AddRange(assignedSchool, otherSchool);
        db.Sections.AddRange(assignedSection, otherSection);
        db.UserSchoolAssignments.Add(UserSchoolAssignment.Create("user-1", assignedSchool.Id));
        db.UserSectionAssignments.Add(UserSectionAssignment.Create("user-1", assignedSection.Id));
        db.UserSchoolAssignments.Add(UserSchoolAssignment.Create("user-2", otherSchool.Id));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var service = new SchoolSelectionService(db);
        var result = await service.GetSectionsAsync(
            "user-1",
            "assigned",
            TestContext.Current.CancellationToken);
        var unassignedSchoolResult = await service.GetSectionsAsync(
            "user-1",
            "other",
            TestContext.Current.CancellationToken);

        Assert.Equal(
            new SchoolSectionsResponse(
                "assigned",
                "Assigned School",
                [new SectionSelectionResponse(
                    "section-a",
                    "Section A",
                    "https://example.test/section-a.png")]),
            result);
        Assert.Null(unassignedSchoolResult);
    }
}
