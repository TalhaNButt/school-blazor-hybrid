using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MyHybridApp2.Application.Abstractions;
using MyHybridApp2.Identity.Authorization;
using MyHybridApp2.Identity.Persistence;
using MyHybridApp2.Identity.SecurityEvents;
using MyHybridApp2.Identity.Users;
using MyHybridApp2.Shared.Auth;
using Npgsql;

namespace MyHybridApp2.Api.IntegrationTests;

public sealed class IdentityPersistenceTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string UniqueViolation = "23505";
    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;

    [Fact]
    public async Task Users_WithTheSameNormalizedEmail_AreRejectedByTheDatabase()
    {
        var ct = TestContext.Current.CancellationToken;
        var email = $"duplicate-{Guid.NewGuid():N}@example.com";

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
            db.Users.Add(NewUser(email));
            await db.SaveChangesAsync(ct);
        }

        await using var secondScope = factory.Services.CreateAsyncScope();
        var secondDb = secondScope.ServiceProvider.GetRequiredService<AuthDbContext>();
        secondDb.Users.Add(NewUser(email.ToUpperInvariant()));

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => secondDb.SaveChangesAsync(ct));
        Assert.Equal(UniqueViolation, Assert.IsType<PostgresException>(exception.InnerException).SqlState);
    }

    [Fact]
    public async Task RoleAssignments_AllowOneActiveSchoolWideAssignment_AndRegrantAfterRevoke()
    {
        var ct = TestContext.Current.CancellationToken;
        var user = await AddUserAsync(ct);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        var first = RoleAssignment.Create(user.Id, Roles.Principal, "oakridge-school", null, SystemActor.Id, Now);
        db.RoleAssignments.Add(first);
        await db.SaveChangesAsync(ct);

        // NULL section ids count as equal, so the same school-wide role cannot be granted twice.
        db.RoleAssignments.Add(RoleAssignment.Create(user.Id, Roles.Principal, "oakridge-school", null, SystemActor.Id, Now));
        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync(ct));
        Assert.Equal(UniqueViolation, Assert.IsType<PostgresException>(exception.InnerException).SqlState);
        db.ChangeTracker.Clear();

        var tracked = await db.RoleAssignments.SingleAsync(item => item.Id == first.Id, ct);
        tracked.Revoke(SystemActor.Id, Now);
        db.RoleAssignments.Add(RoleAssignment.Create(user.Id, Roles.Principal, "oakridge-school", null, SystemActor.Id, Now));
        await db.SaveChangesAsync(ct);

        Assert.Single(await db.RoleAssignments.Where(item => item.UserId == user.Id).ToListAsync(ct));
        Assert.Equal(2, await db.RoleAssignments.IgnoreQueryFilters().CountAsync(item => item.UserId == user.Id, ct));
    }

    [Fact]
    public async Task RoleAssignments_CannotBeHardDeleted()
    {
        var ct = TestContext.Current.CancellationToken;
        var user = await AddUserAsync(ct);
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        var assignment = RoleAssignment.Create(user.Id, Roles.Teacher, "oakridge-school", "grade-10-a", SystemActor.Id, Now);
        db.RoleAssignments.Add(assignment);
        await db.SaveChangesAsync(ct);

        db.RoleAssignments.Remove(assignment);

        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync(ct));
    }

    [Fact]
    public async Task SecurityEvents_AreAppendOnly_EvenForRawSql()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        var securityEvent = SecurityEvent.Create(SecurityEventTypes.SignInFailed, Now, userId: Guid.CreateVersion7());
        db.SecurityEvents.Add(securityEvent);
        await db.SaveChangesAsync(ct);

        securityEvent.GetType().GetProperty(nameof(SecurityEvent.EventType))!.SetValue(securityEvent, "tampered");
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync(ct));
        db.ChangeTracker.Clear();

        var update = await Assert.ThrowsAsync<PostgresException>(() => db.Database.ExecuteSqlAsync(
            $"""UPDATE auth.security_events SET "EventType" = 'tampered' WHERE "Id" = {securityEvent.Id}""", ct));
        var delete = await Assert.ThrowsAsync<PostgresException>(() => db.Database.ExecuteSqlAsync(
            $"""DELETE FROM auth.security_events WHERE "Id" = {securityEvent.Id}""", ct));
        var truncate = await Assert.ThrowsAsync<PostgresException>(() =>
            db.Database.ExecuteSqlRawAsync("TRUNCATE auth.security_events", ct));

        Assert.All([update, delete, truncate], error => Assert.Contains("append-only", error.MessageText, StringComparison.Ordinal));
        var stored = await db.SecurityEvents.AsNoTracking().SingleAsync(item => item.Id == securityEvent.Id, ct);
        Assert.Equal(SecurityEventTypes.SignInFailed, stored.EventType);
    }

    [Theory]
    [InlineData("Teacher", null)]
    [InlineData("Principal", "grade-10-a")]
    [InlineData("Parent", "grade-10-a")]
    [InlineData("Janitor", null)]
    public void RoleAssignment_RejectsInvalidScope(string role, string? sectionId)
    {
        Assert.Throws<ArgumentException>(() =>
            RoleAssignment.Create(Guid.CreateVersion7(), role, "oakridge-school", sectionId, SystemActor.Id, Now));
    }

    [Fact]
    public async Task QueuedEmail_IsDeliveredThroughTheTransport_AndRetriedAfterAFailure()
    {
        var ct = TestContext.Current.CancellationToken;
        var sender = factory.Services.GetRequiredService<IEmailSender>();
        var recipient = $"retry-{Guid.NewGuid():N}@example.com";

        factory.Emails.FailNext(1);
        await sender.QueueAsync(new EmailMessage(recipient, "Subject", "Body", "test"), ct);

        var delivered = await factory.Emails.WaitForAsync(message => message.To == recipient, TimeSpan.FromSeconds(15), ct);
        Assert.Equal("Body", delivered.TextBody);
    }

    [Fact]
    public async Task HealthCheck_CoversBothSchemas()
    {
        var response = await factory.CreateClient().GetAsync("/health", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public void Startup_FailsWhenEmailIsNotConfigured()
    {
        using var misconfigured = factory.WithWebHostBuilder(builder => builder.UseSetting("Email:FromAddress", "not-an-address"));

        var exception = Assert.ThrowsAny<Exception>(() => misconfigured.CreateClient());

        Assert.IsType<OptionsValidationException>(exception.GetBaseException());
    }

    private static AuthUser NewUser(string email)
    {
        var user = AuthUser.CreateInvited(email, "Test User", SystemActor.Id, Now);
        user.NormalizedEmail = email.ToUpperInvariant();
        user.NormalizedUserName = email.ToUpperInvariant();
        user.SecurityStamp = Guid.NewGuid().ToString();
        return user;
    }

    private async Task<AuthUser> AddUserAsync(CancellationToken ct)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        var user = NewUser($"user-{Guid.NewGuid():N}@example.com");
        db.Users.Add(user);
        await db.SaveChangesAsync(ct);
        return user;
    }
}
