using MyHybridApp2.Contracts.Schools;

namespace MyHybridApp2.UI.Services;

public interface IParentChildStore
{
    Task<IReadOnlyList<ParentChildResponse>> GetChildrenAsync(
        CancellationToken cancellationToken = default);
}
