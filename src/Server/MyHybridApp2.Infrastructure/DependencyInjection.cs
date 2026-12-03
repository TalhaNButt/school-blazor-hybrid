using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MyHybridApp2.Application.Abstractions;
using MyHybridApp2.Infrastructure.Email;
using MyHybridApp2.Infrastructure.Persistence;
using MyHybridApp2.Infrastructure.Persistence.Auditing;

namespace MyHybridApp2.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException(
                "Connection string 'Default' not found. Set it via user secrets: " +
                "dotnet user-secrets set \"ConnectionStrings:Default\" \"Host=localhost;...\" --project src/Server/MyHybridApp2.Api");

        // Anonymous until an identity module registers the real current user.
        services.TryAddScoped<ICurrentUser, AnonymousCurrentUser>();
        services.AddScoped<IActorContext, ActorContext>();
        services.AddScoped<AuditSaveChangesInterceptor>();

        services.AddDbContext<AppDbContext>((serviceProvider, options) => options
            .UseNpgsql(connectionString)
            .AddInterceptors(serviceProvider.GetRequiredService<AuditSaveChangesInterceptor>()));
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());

        services.AddHealthChecks().AddDbContextCheck<AppDbContext>("database");

        services.AddOptions<EmailOptions>()
            .Bind(configuration.GetSection(EmailOptions.SectionName))
            .Validate(options => !options.Validate().Any(), "Email settings are invalid. Check the Email configuration section.")
            .ValidateOnStart();
        services.AddSingleton<EmailQueue>();
        services.AddSingleton<IEmailSender, QueuedEmailSender>();
        services.AddSingleton<IEmailTransport, SmtpEmailTransport>();
        services.AddHostedService<EmailDispatcher>();

        return services;
    }
}
