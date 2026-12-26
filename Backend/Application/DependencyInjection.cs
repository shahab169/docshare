using DocShare.Application.Documents;
using DocShare.Application.Users;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace DocShare.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(ApplicationAssembly.Assembly);
        services.AddScoped<AuthService>();
        services.AddScoped<DocumentReader>();
        services.AddScoped<DocumentService>();
        services.AddScoped<DocumentShareService>();
        services.AddScoped<DocumentLiveService>();
        services.AddSingleton(TimeProvider.System);
        return services;
    }
}
