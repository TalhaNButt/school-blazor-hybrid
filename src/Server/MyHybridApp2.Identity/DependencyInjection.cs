using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MyHybridApp2.Identity.Persistence;

namespace MyHybridApp2.Identity;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the identity module. Call it after <c>AddInfrastructure</c>, so the module's current-user
    /// implementation (added in a later phase) replaces the anonymous default.
    /// </summary>
    public static IServiceCollection AddIdentityModule(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Connection string 'Default' not found.");

        services.AddDbContext<AuthDbContext>(options => options.UseNpgsql(
            connectionString,
            npgsql => npgsql.MigrationsHistoryTable(HistoryRepository.DefaultTableName, AuthDbContext.Schema)));

        services.AddHealthChecks().AddDbContextCheck<AuthDbContext>("identity-database");

        return services;
    }
}
