using MyHybridApp2.Contracts.Schools;

namespace MyHybridApp2.Application.Schools;

public interface IParentProfileService
{
    Task<ParentProfileResponse?> GetAsync(string identitySubject, CancellationToken cancellationToken);

    Task<ParentProfileResponse> SyncNameAsync(
        string identitySubject,
        string identityName,
        CancellationToken cancellationToken);

    Task<ParentProfileResponse> UpdateContactDetailsAsync(
        string identitySubject,
        string identityName,
        UpdateParentProfileRequest request,
        CancellationToken cancellationToken);
}
