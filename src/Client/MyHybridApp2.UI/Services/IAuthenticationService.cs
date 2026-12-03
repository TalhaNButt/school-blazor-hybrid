namespace MyHybridApp2.UI.Services;

public interface IAuthenticationService
{
    Task LoginAsync();
    Task LogoutAsync();
    void NavigateToHome();
    void NavigateToLogin();
}
