using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyHybridApp2.Application.Abstractions;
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
        var (firstChildId, _) = await AddChildrenAsync(parentSubject, otherParentSubject);

        using var parentClient = factory.CreateClient();
        parentClient.DefaultRequestHeaders.Add("X-Test-Subject", parentSubject);
        parentClient.DefaultRequestHeaders.Add("X-Test-Role", "parent");
        parentClient.DefaultRequestHeaders.Add("X-Test-Given-Name", "Keycloak");
        parentClient.DefaultRequestHeaders.Add("X-Test-Family-Name", "Parent");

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

    [Fact]
    public async Task ChildProfile_ReturnsOnlyProfileAssignedToAuthenticatedParent()
    {
        var parentSubject = $"parent-{Guid.NewGuid():N}";
        var otherParentSubject = $"parent-{Guid.NewGuid():N}";
        var (firstChildId, secondChildId) = await AddChildrenAsync(parentSubject, otherParentSubject);
        var administeredOn = new DateOnly(2026, 9, 12);
        var issuedOn = new DateOnly(2026, 8, 20);
        var paidOn = new DateOnly(2026, 9, 1);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.StudentContacts.AddRange(
                StudentContact.Create(firstChildId, StudentContactType.Guardian, "Alex Guardian", "Aunt", "+1 555-0111"),
                StudentContact.Create(firstChildId, StudentContactType.Guardian, "Sam Guardian", "Aunt", "+1 555-0112"),
                StudentContact.Create(firstChildId, StudentContactType.Emergency, "Pat Emergency", "Uncle", "+1 555-0113"));
            db.ParentProfiles.Add(ParentProfile.Create(
                parentSubject,
                "Alex Parent",
                "+1 555-0101",
                "alex.parent@example.test"));
            db.StudentHealthProfiles.Add(StudentHealthProfile.Create(
                firstChildId,
                "O+",
                "Peanuts",
                "Asthma",
                "Inhaler",
                "Dr. Example",
                "+1 555-0120",
                "Carry inhaler"));
            db.StudentImmunizations.Add(StudentImmunization.Create(
                firstChildId,
                "Tetanus",
                administeredOn,
                "Dose 2",
                "Family Clinic",
                "Record checked"));
            db.StudentSchoolCards.Add(StudentSchoolCard.Create(
                firstChildId,
                true,
                "CARD-100",
                issuedOn,
                new DateOnly(2027, 8, 20),
                "school-cards/card-100.pdf"));
            db.StudentPayments.Add(StudentPayment.Create(
                firstChildId,
                paidOn,
                "September tuition fee",
                "R-100",
                18500m,
                "PKR",
                "2026-2027",
                StudentPaymentStatus.Paid));
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        using var parentClient = factory.CreateClient();
        parentClient.DefaultRequestHeaders.Add("X-Test-Subject", parentSubject);
        parentClient.DefaultRequestHeaders.Add("X-Test-Role", "parent");

        var response = await parentClient.GetAsync(
            $"/api/me/children/{firstChildId}",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var profile = await response.Content.ReadFromJsonAsync<ParentChildProfileResponse>(
            TestContext.Current.CancellationToken);
        Assert.NotNull(profile);
        Assert.Equal(firstChildId, profile.Id);
        Assert.Equal("First Child", profile.Name);
        Assert.StartsWith("student-", profile.StudentNumber);
        Assert.Equal("Family School", profile.SchoolName);
        Assert.Equal("Grade 4 Section A", profile.SectionName);
        Assert.Contains(profile.Contacts, contact => contact.Type == "Emergency");
        Assert.Contains(profile.Contacts, contact => contact.Type == "Guardian");
        Assert.DoesNotContain(profile.Contacts, contact => contact.Type == "Parent");
        var parent = Assert.Single(profile.Parents);
        Assert.Equal("Keycloak Parent", parent.Name);
        Assert.Equal("+1 555-0101", parent.PhoneNumber);
        Assert.Equal("alex.parent@example.test", parent.Email);
        Assert.Equal("O+", profile.HealthProfile?.BloodType);
        Assert.Equal("Peanuts", profile.HealthProfile?.Allergies);
        Assert.Equal("Asthma", profile.HealthProfile?.MedicalConditions);
        var immunization = Assert.Single(profile.Immunizations);
        Assert.Equal("Tetanus", immunization.VaccineName);
        Assert.Equal(administeredOn, immunization.AdministeredOn);
        Assert.True(profile.SchoolCard?.IsIssued);
        Assert.Equal("CARD-100", profile.SchoolCard?.CardNumber);
        Assert.True(profile.SchoolCard?.HasDocument);
        var payment = Assert.Single(profile.Payments);
        Assert.NotEqual(Guid.Empty, payment.Id);
        Assert.Equal(paidOn, payment.PaidOn);
        Assert.Equal("PKR", payment.CurrencyCode);
        Assert.Equal("Paid", payment.Status);

        var unassignedResponse = await parentClient.GetAsync(
            $"/api/me/children/{secondChildId}",
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, unassignedResponse.StatusCode);
    }

    [Fact]
    public async Task ChildAvatar_CanBeFetchedButNotChangedByAnAssignedParent()
    {
        var parentSubject = $"parent-{Guid.NewGuid():N}";
        var otherParentSubject = $"parent-{Guid.NewGuid():N}";
        var (firstChildId, _) = await AddChildrenAsync(parentSubject, otherParentSubject);
        var avatar = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3 };

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var avatars = scope.ServiceProvider.GetRequiredService<IChildAvatarStorage>();
            var storageKey = await avatars.SaveAsync(
                avatar,
                ".png",
                TestContext.Current.CancellationToken);
            var child = await db.Students.SingleAsync(
                student => student.Id == firstChildId,
                TestContext.Current.CancellationToken);
            child.SetAvatarStorageKey(storageKey);
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        using var parentClient = factory.CreateClient();
        parentClient.DefaultRequestHeaders.Add("X-Test-Subject", parentSubject);
        parentClient.DefaultRequestHeaders.Add("X-Test-Role", "parent");

        using var uploadContent = new ByteArrayContent(avatar);
        uploadContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
        var uploadResponse = await parentClient.PutAsync(
            $"/api/me/children/{firstChildId}/avatar",
            uploadContent,
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.MethodNotAllowed, uploadResponse.StatusCode);

        var avatarResponse = await parentClient.GetAsync(
            $"/api/me/children/{firstChildId}/avatar",
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, avatarResponse.StatusCode);
        Assert.Equal("image/png", avatarResponse.Content.Headers.ContentType?.MediaType);
        Assert.Equal(avatar, await avatarResponse.Content.ReadAsByteArrayAsync(
            TestContext.Current.CancellationToken));

        using var otherParentClient = factory.CreateClient();
        otherParentClient.DefaultRequestHeaders.Add("X-Test-Subject", otherParentSubject);
        otherParentClient.DefaultRequestHeaders.Add("X-Test-Role", "parent");
        var unauthorizedResponse = await otherParentClient.GetAsync(
            $"/api/me/children/{firstChildId}/avatar",
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, unauthorizedResponse.StatusCode);
    }

    private async Task<(Guid FirstChildId, Guid SecondChildId)> AddChildrenAsync(
        string parentSubject,
        string otherParentSubject)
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
        return (firstChild.Id, secondChild.Id);
    }
}
