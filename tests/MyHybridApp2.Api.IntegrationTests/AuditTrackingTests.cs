using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyHybridApp2.Application.Abstractions;
using MyHybridApp2.Contracts.Calendar;
using MyHybridApp2.Domain.Calendar;
using MyHybridApp2.Domain.ClassRecords;
using MyHybridApp2.Domain.Posts;
using MyHybridApp2.Infrastructure.Persistence;

namespace MyHybridApp2.Api.IntegrationTests;

public sealed class AuditTrackingTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task CalendarEvent_CreateUpdateDelete_RecordsTimestampsAndSoftDeletes()
    {
        var ct = TestContext.Current.CancellationToken;
        var client = factory.CreateClient();

        var created = await CreateEventAsync(client, ct);
        var afterCreate = await LoadEventAsync(factory, created.Id, ct);
        Assert.InRange(DateTimeOffset.UtcNow - afterCreate.CreatedAt, TimeSpan.Zero, TimeSpan.FromMinutes(1));
        Assert.Equal(afterCreate.CreatedAt, afterCreate.UpdatedAt);
        Assert.Null(afterCreate.CreatedByUserId);
        Assert.Null(afterCreate.DeletedAt);

        var update = await client.PutAsJsonAsync($"/api/calendar-events/{created.Id}", UpdateRequest(), ct);
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var afterUpdate = await LoadEventAsync(factory, created.Id, ct);
        Assert.Equal(afterCreate.CreatedAt, afterUpdate.CreatedAt);
        Assert.True(afterUpdate.UpdatedAt > afterCreate.UpdatedAt);

        var delete = await client.DeleteAsync($"/api/calendar-events/{created.Id}", ct);
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/calendar-events/{created.Id}", ct)).StatusCode);
        var list = await client.GetFromJsonAsync<List<CalendarEventResponse>>("/api/calendar-events", ct);
        Assert.DoesNotContain(list!, item => item.Id == created.Id);

        var afterDelete = await LoadEventAsync(factory, created.Id, ct);
        Assert.NotNull(afterDelete.DeletedAt);
        Assert.Equal(afterUpdate.CreatedAt, afterDelete.CreatedAt);
    }

    [Fact]
    public async Task AuthenticatedUsers_AreRecordedAsCreatorModifierAndDeleter()
    {
        var ct = TestContext.Current.CancellationToken;
        var creatorId = Guid.CreateVersion7();
        var editorId = Guid.CreateVersion7();
        await using var creatorHost = WithCurrentUser(factory, creatorId);
        await using var editorHost = WithCurrentUser(factory, editorId);
        var editor = editorHost.CreateClient();

        var created = await CreateEventAsync(creatorHost.CreateClient(), ct);
        await editor.PutAsJsonAsync($"/api/calendar-events/{created.Id}", UpdateRequest(), ct);
        var afterUpdate = await LoadEventAsync(factory, created.Id, ct);

        Assert.Equal(creatorId, afterUpdate.CreatedByUserId);
        Assert.Equal(editorId, afterUpdate.UpdatedByUserId);

        await editor.DeleteAsync($"/api/calendar-events/{created.Id}", ct);
        var afterDelete = await LoadEventAsync(factory, created.Id, ct);

        Assert.Equal(creatorId, afterDelete.CreatedByUserId);
        Assert.Equal(editorId, afterDelete.DeletedByUserId);
    }

    [Fact]
    public async Task AuditFieldsInRequestBody_AreIgnored()
    {
        var ct = TestContext.Current.CancellationToken;
        var spoofedUserId = Guid.CreateVersion7();
        var startsAt = DateTimeOffset.UtcNow.AddDays(1);
        var payload = new
        {
            title = "Spoofed",
            category = "Exam",
            location = "Room 1",
            description = "",
            startsAt,
            endsAt = startsAt.AddHours(1),
            reminderMinutesBefore = 15,
            createdAt = "2000-01-01T00:00:00Z",
            createdByUserId = spoofedUserId,
            updatedByUserId = spoofedUserId,
            deletedAt = "2000-01-01T00:00:00Z"
        };

        var response = await factory.CreateClient().PostAsJsonAsync("/api/calendar-events", payload, ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<CalendarEventResponse>(ct);
        var stored = await LoadEventAsync(factory, created!.Id, ct);
        Assert.Null(stored.CreatedByUserId);
        Assert.Null(stored.UpdatedByUserId);
        Assert.Null(stored.DeletedAt);
        Assert.InRange(DateTimeOffset.UtcNow - stored.CreatedAt, TimeSpan.Zero, TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task CreationAndDeletionFields_CannotBeOverwrittenOnUpdate()
    {
        var ct = TestContext.Current.CancellationToken;
        var created = await CreateEventAsync(factory.CreateClient(), ct);
        var original = await LoadEventAsync(factory, created.Id, ct);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var calendarEvent = await db.CalendarEvents.SingleAsync(item => item.Id == created.Id, ct);
            var entry = db.Entry(calendarEvent);
            entry.Property(item => item.CreatedAt).CurrentValue = new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero);
            entry.Property(item => item.CreatedByUserId).CurrentValue = Guid.CreateVersion7();
            entry.Property(item => item.DeletedAt).CurrentValue = DateTimeOffset.UtcNow;
            calendarEvent.Update("Changed", "Exam", "Room 9", "", calendarEvent.StartsAt, calendarEvent.EndsAt, 15);
            await db.SaveChangesAsync(ct);
        }

        var stored = await LoadEventAsync(factory, created.Id, ct);
        Assert.Equal("Changed", stored.Title);
        Assert.Equal(original.CreatedAt, stored.CreatedAt);
        Assert.Null(stored.CreatedByUserId);
        Assert.Null(stored.DeletedAt);
    }

    [Fact]
    public async Task SystemActor_IsRecordedForSystemWork()
    {
        var ct = TestContext.Current.CancellationToken;
        var post = Post.Create("System", "Scheduled post", null, null);

        using (var scope = factory.Services.CreateScope())
        {
            scope.ServiceProvider.GetRequiredService<IActorContext>().UseSystemActor();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Posts.Add(post);
            await db.SaveChangesAsync(ct);
        }

        using var readScope = factory.Services.CreateScope();
        var stored = await readScope.ServiceProvider.GetRequiredService<AppDbContext>().Posts
            .AsNoTracking()
            .SingleAsync(item => item.Id == post.Id, ct);
        Assert.Equal(SystemActor.Id, stored.CreatedByUserId);
        Assert.Equal(SystemActor.Id, stored.UpdatedByUserId);
    }

    [Fact]
    public async Task SystemActor_CannotBeUsedInAnAuthenticatedUsersScope()
    {
        await using var host = WithCurrentUser(factory, Guid.CreateVersion7());
        using var scope = host.Services.CreateScope();

        var actor = scope.ServiceProvider.GetRequiredService<IActorContext>();

        Assert.Throws<InvalidOperationException>(actor.UseSystemActor);
        Assert.False(actor.IsSystem);
    }

    [Fact]
    public async Task SoftDeletedAttendance_DoesNotBlockRecordingTheSameStudentAndDateAgain()
    {
        var ct = TestContext.Current.CancellationToken;
        var date = new DateOnly(2026, 1, 5);
        var studentId = $"audit-{Guid.NewGuid():N}";

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var first = StudentAttendance.Create("audit-school", "audit-section", studentId, date, isPresent: true);
        db.StudentAttendances.Add(first);
        await db.SaveChangesAsync(ct);

        db.StudentAttendances.Remove(first);
        await db.SaveChangesAsync(ct);
        db.StudentAttendances.Add(StudentAttendance.Create("audit-school", "audit-section", studentId, date, isPresent: false));
        await db.SaveChangesAsync(ct);

        var rows = await db.StudentAttendances
            .IgnoreQueryFilters([AppDbContext.SoftDeleteFilter])
            .AsNoTracking()
            .Where(item => item.StudentId == studentId)
            .ToListAsync(ct);
        Assert.Equal(2, rows.Count);
        Assert.Single(rows, item => item.DeletedAt is null);
        Assert.Single(await db.StudentAttendances.Where(item => item.StudentId == studentId).ToListAsync(ct));
    }

    private static async Task<CalendarEventResponse> CreateEventAsync(HttpClient client, CancellationToken ct)
    {
        var startsAt = DateTimeOffset.UtcNow.AddDays(1);
        var response = await client.PostAsJsonAsync(
            "/api/calendar-events",
            new CreateCalendarEventRequest("Audit test", "Exam", "Room 1", "", startsAt, startsAt.AddHours(1), 15),
            ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CalendarEventResponse>(ct))!;
    }

    private static UpdateCalendarEventRequest UpdateRequest()
    {
        var startsAt = DateTimeOffset.UtcNow.AddDays(2);
        return new UpdateCalendarEventRequest("Audit test - updated", "Exam", "Room 2", "", startsAt, startsAt.AddHours(1), 30);
    }

    private static async Task<CalendarEvent> LoadEventAsync(WebApplicationFactory<Program> host, Guid id, CancellationToken ct)
    {
        using var scope = host.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<AppDbContext>().CalendarEvents
            .IgnoreQueryFilters([AppDbContext.SoftDeleteFilter])
            .AsNoTracking()
            .SingleAsync(item => item.Id == id, ct);
    }

    /// <summary>
    /// Stands in for the identity module until Phase C, so actor propagation can be tested end to end.
    /// </summary>
    private static WebApplicationFactory<Program> WithCurrentUser(ApiFactory baseFactory, Guid userId) =>
        baseFactory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddScoped<ICurrentUser>(_ => new FixedCurrentUser(userId))));

    private sealed class FixedCurrentUser(Guid userId) : ICurrentUser
    {
        public bool IsAuthenticated => true;

        public Guid? UserId => userId;
    }
}
