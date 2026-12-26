using DocShare.Application.Config;
using DocShare.WebApi.ServiceBuilders;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Models;

namespace DocShare.WebApi;

public static class DependencyInjection
{
    public static IServiceCollection AddWebApi(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Components ??= new OpenApiComponents();
                document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Description = "Enter the JWT token."
                };
                document.SecurityRequirements.Add(new OpenApiSecurityRequirement
                {
                    [new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
                    }] = []
                });
                return Task.CompletedTask;
            });
        });

        services.AddJwtService(configuration);
        services.AddApiControllers();
        services.AddLiveUpdates();
        services.AddHealthChecks();
        services.AddRateLimiting(configuration);

        services.AddOptions<CorsConfig>()
            .Configure(options => options.Origins = configuration.GetSection("CorsOrigins").Get<string[]>() ?? []);
        services.AddCors();
        services.AddOptions<CorsOptions>()
            .Configure<IOptions<CorsConfig>>((cors, settings) => cors.AddDefaultPolicy(policy =>
                policy.WithOrigins(settings.Value.Origins).AllowAnyMethod().AllowAnyHeader()));

        return services;
    }
}
