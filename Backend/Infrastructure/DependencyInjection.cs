using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DocShare.Infrastructure;

/// <summary>Registers everything in Infrastructure. Each area has its own file in DependencyInjection/.</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        => services
            .AddSecurity()
            .AddPersistence(configuration)
            .AddDocuments();
}
