using Microsoft.EntityFrameworkCore;
using MyHybridApp2.Application.Abstractions;
using MyHybridApp2.Contracts.Schools;

namespace MyHybridApp2.Application.Schools;

public sealed class SchoolSelectionService(IAppDbContext db) : ISchoolSelectionService
{
    public async Task<IReadOnlyList<SchoolSelectionResponse>> GetSchoolsAsync(
        string identitySubject,
        CancellationToken cancellationToken) =>
        await (
            from assignment in db.UserSchoolAssignments.AsNoTracking()
            join school in db.Schools.AsNoTracking() on assignment.SchoolId equals school.Id
            where assignment.IdentitySubject == identitySubject
            orderby school.Name
            select new SchoolSelectionResponse(school.Code, school.Name, school.ImageUrl))
        .ToListAsync(cancellationToken);

    public async Task<SchoolSectionsResponse?> GetSectionsAsync(
        string identitySubject,
        string schoolCode,
        CancellationToken cancellationToken)
    {
        var assignedSchool = await (
                from assignment in db.UserSchoolAssignments.AsNoTracking()
                join schoolRecord in db.Schools.AsNoTracking() on assignment.SchoolId equals schoolRecord.Id
                where assignment.IdentitySubject == identitySubject && schoolRecord.Code == schoolCode
                select new { schoolRecord.Id, schoolRecord.Code, schoolRecord.Name })
            .SingleOrDefaultAsync(cancellationToken);

        if (assignedSchool is null)
        {
            return null;
        }

        var sections = await (
                from assignment in db.UserSectionAssignments.AsNoTracking()
                join section in db.Sections.AsNoTracking() on assignment.SectionId equals section.Id
                where assignment.IdentitySubject == identitySubject && section.SchoolId == assignedSchool.Id
                orderby section.Name
                select new SectionSelectionResponse(section.Code, section.Name, section.ImageUrl))
            .ToListAsync(cancellationToken);

        return new SchoolSectionsResponse(assignedSchool.Code, assignedSchool.Name, sections);
    }
}
