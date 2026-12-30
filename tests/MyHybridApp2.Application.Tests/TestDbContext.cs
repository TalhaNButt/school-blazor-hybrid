using Microsoft.EntityFrameworkCore;
using MyHybridApp2.Application.Abstractions;
using MyHybridApp2.Domain.Calendar;
using MyHybridApp2.Domain.ClassRecords;
using MyHybridApp2.Domain.Posts;
using MyHybridApp2.Domain.Schools;
using MyHybridApp2.Domain.TeacherProfiles;
using MyHybridApp2.Domain.UserProfiles;

namespace MyHybridApp2.Application.Tests;

/// <summary>
/// In-memory <see cref="IAppDbContext"/> so Application tests stay independent of Infrastructure.
/// </summary>
internal sealed class TestDbContext(DbContextOptions<TestDbContext> options) : DbContext(options), IAppDbContext
{
    public DbSet<CalendarEvent> CalendarEvents => Set<CalendarEvent>();
    public DbSet<StudentAttendance> StudentAttendances => Set<StudentAttendance>();
    public DbSet<StudentDiaryEntry> StudentDiaryEntries => Set<StudentDiaryEntry>();
    public DbSet<Post> Posts => Set<Post>();
    public DbSet<PostComment> PostComments => Set<PostComment>();
    public DbSet<School> Schools => Set<School>();
    public DbSet<Section> Sections => Set<Section>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<StudentContact> StudentContacts => Set<StudentContact>();
    public DbSet<StudentHealthProfile> StudentHealthProfiles => Set<StudentHealthProfile>();
    public DbSet<StudentImmunization> StudentImmunizations => Set<StudentImmunization>();
    public DbSet<StudentSchoolCard> StudentSchoolCards => Set<StudentSchoolCard>();
    public DbSet<StudentPayment> StudentPayments => Set<StudentPayment>();
    public DbSet<ParentProfile> ParentProfiles => Set<ParentProfile>();
    public DbSet<TeacherProfile> TeacherProfiles => Set<TeacherProfile>();
    public DbSet<ParentStudentAssignment> ParentStudentAssignments => Set<ParentStudentAssignment>();
    public DbSet<UserSchoolAssignment> UserSchoolAssignments => Set<UserSchoolAssignment>();
    public DbSet<UserSectionAssignment> UserSectionAssignments => Set<UserSectionAssignment>();
    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();

    public static TestDbContext Create() =>
        new(new DbContextOptionsBuilder<TestDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
}
