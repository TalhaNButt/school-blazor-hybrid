using MyHybridApp2.Contracts.TeacherProfiles;

namespace MyHybridApp2.UI.Services;

public interface ITeacherProfileStore
{
    Task<TeacherProfileResponse?> GetCurrentAsync(CancellationToken cancellationToken = default);
}
