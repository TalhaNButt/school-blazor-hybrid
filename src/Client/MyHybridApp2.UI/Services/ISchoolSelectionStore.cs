using MyHybridApp2.Contracts.Schools;

namespace MyHybridApp2.UI.Services;

public interface ISchoolSelectionStore
{
    Task<IReadOnlyList<SchoolSelectionResponse>> GetSchoolsAsync(
        CancellationToken cancellationToken = default);

    Task<SchoolSectionsResponse?> GetSectionsAsync(
        string schoolId,
        CancellationToken cancellationToken = default);
}
