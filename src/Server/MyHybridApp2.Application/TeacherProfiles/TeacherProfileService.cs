using Microsoft.EntityFrameworkCore;
using MyHybridApp2.Application.Abstractions;
using MyHybridApp2.Contracts.TeacherProfiles;

namespace MyHybridApp2.Application.TeacherProfiles;

public sealed class TeacherProfileService(IAppDbContext db) : ITeacherProfileService
{
    public Task<TeacherProfileResponse?> GetAsync(
        string identitySubject,
        CancellationToken cancellationToken) =>
        db.TeacherProfiles
            .AsNoTracking()
            .Where(profile => profile.IdentitySubject == identitySubject)
            .Select(profile => new TeacherProfileResponse(
                profile.FirstName,
                profile.MiddleName,
                profile.LastName,
                profile.Gender,
                profile.BloodGroup,
                profile.DateOfBirth,
                profile.ContactNumber,
                profile.Email,
                profile.AcademicInstitute,
                profile.AcademicDegree,
                profile.Experience))
            .SingleOrDefaultAsync(cancellationToken);
}
