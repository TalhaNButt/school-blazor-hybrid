namespace MyHybridApp2.UI.Services;

public interface IAuthenticationService
{
    Task LoginAsync();
    Task LogoutAsync();
    Task NavigateToHomeAsync();
    void NavigateToLogin();
}
