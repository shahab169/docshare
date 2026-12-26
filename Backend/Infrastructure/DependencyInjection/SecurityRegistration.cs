using DocShare.Application.Abstractions;
using DocShare.Application.Common;
using DocShare.Infrastructure.Security;
using Microsoft.Extensions.DependencyInjection;

namespace DocShare.Infrastructure;

/// <summary>Who is calling, and the access tokens.</summary>
internal static class SecurityRegistration
{
    public static IServiceCollection AddSecurity(this IServiceCollection services)
    {
        services.AddScoped<ICurrentUser, CurrentUser>();
        services.AddScoped<IAccessTokenFactory, AccessTokenFactory>();
        return services;
    }
}
