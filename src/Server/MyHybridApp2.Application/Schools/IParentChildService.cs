using MyHybridApp2.Contracts.Schools;

namespace MyHybridApp2.Application.Schools;

public interface IParentChildService
{
    Task<IReadOnlyList<ParentChildResponse>> GetChildrenAsync(
        string identitySubject,
        CancellationToken cancellationToken);

    Task<ParentChildProfileResponse?> GetChildProfileAsync(
        string identitySubject,
        Guid studentId,
        CancellationToken cancellationToken);

    Task<string?> GetChildAvatarStorageKeyAsync(
        string identitySubject,
        Guid studentId,
        CancellationToken cancellationToken);

}
