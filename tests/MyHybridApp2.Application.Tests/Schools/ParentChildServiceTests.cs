using MyHybridApp2.Application.Schools;
using MyHybridApp2.Contracts.Schools;
using MyHybridApp2.Domain.Schools;

namespace MyHybridApp2.Application.Tests.Schools;

public sealed class ParentChildServiceTests
{
    [Fact]
    public async Task GetChildrenAsync_ReturnsOnlyChildrenAssociatedWithTheParent()
    {
        await using var db = TestDbContext.Create();
        var school = School.Create("school", "School", "https://example.test/school.png");
        var section = Section.Create(school.Id, "section", "Section", "https://example.test/section.png");
        var firstChild = Student.Create(section.Id, "Alex Student", "S-001");
        var secondChild = Student.Create(section.Id, "Sam Student", "S-002");
        db.Schools.Add(school);
        db.Sections.Add(section);
        db.Students.AddRange(firstChild, secondChild);
        db.ParentStudentAssignments.AddRange(
            ParentStudentAssignment.Create("parent-1", firstChild.Id),
            ParentStudentAssignment.Create("parent-2", secondChild.Id));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await new ParentChildService(db)
            .GetChildrenAsync("parent-1", TestContext.Current.CancellationToken);

        Assert.Equal([new ParentChildResponse(firstChild.Id, "Alex Student")], result);
    }

    [Fact]
    public async Task GetChildrenAsync_ReturnsAllAssignedChildrenAcrossSchools()
    {
        await using var db = TestDbContext.Create();
        var firstSchool = School.Create("school-a", "School A", "https://example.test/a.png");
        var secondSchool = School.Create("school-b", "School B", "https://example.test/b.png");
        var firstSection = Section.Create(firstSchool.Id, "section-a", "Section A", "https://example.test/a.png");
        var secondSection = Section.Create(secondSchool.Id, "section-b", "Section B", "https://example.test/b.png");
        var firstChild = Student.Create(firstSection.Id, "Alex Student", "S-101");
        var secondChild = Student.Create(secondSection.Id, "Sam Student", "S-202");
        db.Schools.AddRange(firstSchool, secondSchool);
        db.Sections.AddRange(firstSection, secondSection);
        db.Students.AddRange(firstChild, secondChild);
        db.ParentStudentAssignments.AddRange(
            ParentStudentAssignment.Create("parent-1", firstChild.Id),
            ParentStudentAssignment.Create("parent-1", secondChild.Id));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var result = await new ParentChildService(db)
            .GetChildrenAsync("parent-1", TestContext.Current.CancellationToken);

        Assert.Equal(
            [
                new ParentChildResponse(firstChild.Id, "Alex Student"),
                new ParentChildResponse(secondChild.Id, "Sam Student")
            ],
            result);
    }

    [Fact]
    public async Task GetChildProfileAsync_ReturnsProfileOnlyForAnAssignedChild()
    {
        await using var db = TestDbContext.Create();
        var school = School.Create("school", "School", "https://example.test/school.png");
        var section = Section.Create(school.Id, "section", "Section", "https://example.test/section.png");
        var firstChild = Student.Create(section.Id, "Alex Student", "S-001");
        var secondChild = Student.Create(section.Id, "Sam Student", "S-002");
        db.Schools.Add(school);
        db.Sections.Add(section);
        db.Students.AddRange(firstChild, secondChild);
        db.ParentStudentAssignments.AddRange(
            ParentStudentAssignment.Create("parent-1", firstChild.Id),
            ParentStudentAssignment.Create("parent-3", firstChild.Id),
            ParentStudentAssignment.Create("parent-2", secondChild.Id));
        db.ParentProfiles.Add(ParentProfile.Create(
            "parent-1",
            "Alex Parent",
            "+1 555-0111",
            "parent@example.test"));
        db.StudentContacts.AddRange(
            StudentContact.Create(firstChild.Id, StudentContactType.Parent, "Outdated parent contact"),
            StudentContact.Create(firstChild.Id, StudentContactType.Guardian, "Sam Guardian"),
            StudentContact.Create(firstChild.Id, StudentContactType.Emergency, "Pat Emergency"));
        db.StudentImmunizations.Add(StudentImmunization.Create(
            firstChild.Id,
            "Tetanus",
            new DateOnly(2026, 9, 12),
            "Dose 2"));
        db.StudentPayments.Add(StudentPayment.Create(
            firstChild.Id,
            new DateOnly(2026, 9, 1),
            "September fee",
            "R-001",
            18500m,
            "PKR",
            "2026-2027",
            StudentPaymentStatus.Paid));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var service = new ParentChildService(db);
        var result = await service.GetChildProfileAsync(
            "parent-1",
            firstChild.Id,
            TestContext.Current.CancellationToken);
        var unassignedChild = await service.GetChildProfileAsync(
            "parent-1",
            secondChild.Id,
            TestContext.Current.CancellationToken);

        Assert.NotNull(result);
        Assert.Equal(firstChild.Id, result.Id);
        Assert.Equal("Alex Student", result.Name);
        Assert.Equal("S-001", result.StudentNumber);
        Assert.Equal("School", result.SchoolName);
        Assert.Equal("Section", result.SectionName);
        Assert.Equal(2, result.Parents.Count);
        var parent = Assert.Single(result.Parents, item => item.Name == "Alex Parent");
        Assert.Equal("+1 555-0111", parent.PhoneNumber);
        Assert.Equal("parent@example.test", parent.Email);
        Assert.Contains(result.Parents, item => item.Name is null);
        Assert.Equal(2, result.Contacts.Count);
        Assert.DoesNotContain(result.Contacts, contact => contact.Type == "Parent");
        Assert.Contains(result.Contacts, contact => contact.Type == "Guardian");
        Assert.Contains(result.Contacts, contact => contact.Type == "Emergency");
        Assert.Null(result.HealthProfile);
        var immunization = Assert.Single(result.Immunizations);
        Assert.Equal("Tetanus", immunization.VaccineName);
        Assert.Null(result.SchoolCard);
        var payment = Assert.Single(result.Payments);
        Assert.Equal("PKR", payment.CurrencyCode);
        Assert.Equal("Paid", payment.Status);
        Assert.Null(unassignedChild);
    }

}
