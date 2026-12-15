using MyHybridApp2.Contracts.Schools;

namespace MyHybridApp2.Application.Schools;

public interface ISchoolSelectionService
{
    Task<IReadOnlyList<SchoolSelectionResponse>> GetSchoolsAsync(
        string identitySubject,
        CancellationToken cancellationToken);

    Task<SchoolSectionsResponse?> GetSectionsAsync(
        string identitySubject,
        string schoolCode,
        CancellationToken cancellationToken);
}
