using Microsoft.EntityFrameworkCore;
using MyHybridApp2.Application.Abstractions;
using MyHybridApp2.Contracts.Schools;

namespace MyHybridApp2.Application.Schools;

public sealed class ParentChildService(IAppDbContext db) : IParentChildService
{
    public async Task<IReadOnlyList<ParentChildResponse>> GetChildrenAsync(
        string identitySubject,
        CancellationToken cancellationToken) =>
        await (
            from assignment in db.ParentStudentAssignments.AsNoTracking()
            join student in db.Students.AsNoTracking() on assignment.StudentId equals student.Id
            where assignment.IdentitySubject == identitySubject
            orderby student.Name
            select new ParentChildResponse(student.Id, student.Name))
        .ToListAsync(cancellationToken);

    public async Task<ParentChildProfileResponse?> GetChildProfileAsync(
        string identitySubject,
        Guid studentId,
        CancellationToken cancellationToken) =>
        await (
            from assignment in db.ParentStudentAssignments.AsNoTracking()
            join student in db.Students.AsNoTracking() on assignment.StudentId equals student.Id
            join section in db.Sections.AsNoTracking() on student.SectionId equals section.Id
            join school in db.Schools.AsNoTracking() on section.SchoolId equals school.Id
            where assignment.IdentitySubject == identitySubject && student.Id == studentId
            select new ParentChildProfileResponse(
                student.Id,
                student.Name,
                student.StudentNumber,
                school.Name,
                section.Name))
        .SingleOrDefaultAsync(cancellationToken);

    public async Task<string?> GetChildAvatarStorageKeyAsync(
        string identitySubject,
        Guid studentId,
        CancellationToken cancellationToken) =>
        await (
            from assignment in db.ParentStudentAssignments.AsNoTracking()
            join student in db.Students.AsNoTracking() on assignment.StudentId equals student.Id
            where assignment.IdentitySubject == identitySubject && student.Id == studentId
            select student.AvatarStorageKey)
        .SingleOrDefaultAsync(cancellationToken);

}
