using DocShare.Application.Abstractions;
using DocShare.Application.Config;
using DocShare.Infrastructure.Persistence;
using DocShare.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Npgsql;

namespace DocShare.Infrastructure;

/// <summary>PostgreSQL and the repositories.</summary>
internal static class PersistenceRegistration
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        // Fail startup when the database connection string is missing.
        services.AddOptions<ConnectionStringsConfig>()
            .Bind(configuration.GetSection("ConnectionStrings"))
            .Validate(settings => !string.IsNullOrWhiteSpace(settings.DefaultConnection), "ConnectionStrings:DefaultConnection is required.")
            .ValidateOnStart();

        // A slow or restarting database is tried twice more. Should a save have gone through although its answer was lost,
        // the unique indexes and the document's version refuse the second try, so nothing is saved twice.
        services.AddDbContext<AppDbContext>((provider, options) =>
            options.UseNpgsql(
                provider.GetRequiredService<IOptions<ConnectionStringsConfig>>().Value.DefaultConnection,
                npgsql => npgsql.EnableRetryOnFailure(maxRetryCount: 2, maxRetryDelay: TimeSpan.FromSeconds(2), errorCodesToAdd: [PostgresErrorCodes.AdminShutdown])));

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IDocumentRepository, DocumentRepository>();
        return services;
    }
}
