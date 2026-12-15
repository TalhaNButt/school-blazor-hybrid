using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Authorization;
using MyHybridApp2.Contracts.TeacherProfiles;
using MyHybridApp2.UI.Services;

namespace MyHybridApp2.UI;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the UI's client services. Each host (MAUI, a future web app) supplies the API base address.
    /// </summary>
    public static IServiceCollection AddMyHybridApp2UI(this IServiceCollection services, Uri apiBaseAddress)
    {
        services.AddAuthorizationCore(options =>
        {
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();
        });
        services.AddCascadingAuthenticationState();
        services.AddScoped<AuthenticationService>();
        services.AddScoped<IAuthenticationService>(provider =>
            provider.GetRequiredService<AuthenticationService>());
        services.AddScoped<AuthenticationStateProvider>(provider =>
            provider.GetRequiredService<AuthenticationService>());
        services.AddScoped<IBottomNavigationService, BottomNavigationService>();
        services.AddTransient<BearerTokenHandler>();
        services.AddHttpClient<ICalendarEventStore, ApiCalendarEventStore>(client => client.BaseAddress = apiBaseAddress)
            .AddHttpMessageHandler<BearerTokenHandler>();
        services.AddHttpClient<ISectionRecordStore, ApiSectionRecordStore>(client => client.BaseAddress = apiBaseAddress)
            .AddHttpMessageHandler<BearerTokenHandler>();
        services.AddHttpClient<ISchoolSelectionStore, ApiSchoolSelectionStore>(client => client.BaseAddress = apiBaseAddress)
            .AddHttpMessageHandler<BearerTokenHandler>();
        services.AddHttpClient<IParentChildStore, ApiParentChildStore>(client => client.BaseAddress = apiBaseAddress)
            .AddHttpMessageHandler<BearerTokenHandler>();
        services.AddHttpClient<IUserAvatarService, ApiUserAvatarService>(client => client.BaseAddress = apiBaseAddress)
            .AddHttpMessageHandler<BearerTokenHandler>();
        services.AddHttpClient<ITeacherProfileStore, ApiTeacherProfileStore>(client => client.BaseAddress = apiBaseAddress)
            .AddHttpMessageHandler<BearerTokenHandler>();
        services.AddHttpClient<ApiPostService>(client => client.BaseAddress = apiBaseAddress)
            .AddHttpMessageHandler<BearerTokenHandler>();
        services.AddScoped<IPostService>(serviceProvider => serviceProvider.GetRequiredService<ApiPostService>());

        return services;
    }
}
