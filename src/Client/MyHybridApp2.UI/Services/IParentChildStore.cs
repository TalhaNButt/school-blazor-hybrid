using MyHybridApp2.Contracts.Schools;

namespace MyHybridApp2.UI.Services;

public interface IParentChildStore
{
    Task<IReadOnlyList<ParentChildResponse>> GetChildrenAsync(
        CancellationToken cancellationToken = default);

    Task<ParentChildProfileResponse?> GetChildProfileAsync(
        Guid childId,
        CancellationToken cancellationToken = default);

    Task<string?> GetChildAvatarDataUriAsync(
        Guid childId,
        CancellationToken cancellationToken = default);

}
