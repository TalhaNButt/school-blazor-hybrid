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
}
