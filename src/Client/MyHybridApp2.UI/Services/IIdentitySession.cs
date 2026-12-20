namespace MyHybridApp2.UI.Services;

public interface IIdentitySession
{
    Task<string?> GetAccessTokenAsync(CancellationToken cancellationToken = default);
    Task SignInAsync(CancellationToken cancellationToken = default);
    Task SignOutAsync(CancellationToken cancellationToken = default);
}
