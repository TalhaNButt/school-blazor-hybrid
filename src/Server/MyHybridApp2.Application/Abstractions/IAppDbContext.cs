using Microsoft.EntityFrameworkCore;
using MyHybridApp2.Domain.Calendar;
using MyHybridApp2.Domain.ClassRecords;
using MyHybridApp2.Domain.Posts;
using MyHybridApp2.Domain.Schools;
using MyHybridApp2.Domain.TeacherProfiles;
using MyHybridApp2.Domain.UserProfiles;

namespace MyHybridApp2.Application.Abstractions;

public interface IAppDbContext
{
    DbSet<CalendarEvent> CalendarEvents { get; }
    DbSet<StudentAttendance> StudentAttendances { get; }
    DbSet<StudentDiaryEntry> StudentDiaryEntries { get; }
    DbSet<Post> Posts { get; }
    DbSet<PostComment> PostComments { get; }
    DbSet<School> Schools { get; }
    DbSet<Section> Sections { get; }
    DbSet<Student> Students { get; }
    DbSet<StudentContact> StudentContacts { get; }
    DbSet<StudentHealthProfile> StudentHealthProfiles { get; }
    DbSet<StudentImmunization> StudentImmunizations { get; }
    DbSet<StudentSchoolCard> StudentSchoolCards { get; }
    DbSet<StudentPayment> StudentPayments { get; }
    DbSet<ParentProfile> ParentProfiles { get; }
    DbSet<TeacherProfile> TeacherProfiles { get; }
    DbSet<ParentStudentAssignment> ParentStudentAssignments { get; }
    DbSet<UserSchoolAssignment> UserSchoolAssignments { get; }
    DbSet<UserSectionAssignment> UserSectionAssignments { get; }
    DbSet<UserProfile> UserProfiles { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
