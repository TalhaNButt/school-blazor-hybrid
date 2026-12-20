using MyHybridApp2.Contracts.TeacherProfiles;

namespace MyHybridApp2.Application.TeacherProfiles;

public interface ITeacherProfileService
{
    Task<TeacherProfileResponse?> GetAsync(string identitySubject, CancellationToken cancellationToken);
}
