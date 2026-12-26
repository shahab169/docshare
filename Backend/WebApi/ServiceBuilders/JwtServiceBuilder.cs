using System.Security.Claims;
using System.Text;
using DocShare.Application.Config;
using DocShare.WebApi.Hubs;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace DocShare.WebApi.ServiceBuilders;

public static class JwtServiceBuilder
{
    public static IServiceCollection AddJwtService(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<JwtConfig>()
            .Bind(configuration.GetSection("Jwt"))
            .Validate(jwt => jwt.Validate().Count == 0,
                $"Jwt configuration is invalid: Key (at least {JwtConfig.MinimumKeyBytes} characters), Issuer, Audience and a DurationInMinutes above 0 are required.")
            .ValidateOnStart();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtConfig>>((options, jwtOptions) =>
            {
                var jwt = jwtOptions.Value;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    NameClaimType = ClaimTypes.NameIdentifier,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(jwt.Key)),
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience
                };
                // A browser can't set headers on a WebSocket, so SignalR sends the token in the address. Only the hub accepts that.
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var token = context.Request.Query["access_token"].ToString();
                        if (token.Length > 0 && context.Request.Path.StartsWithSegments(SignalRConstants.HubPath))
                            context.Token = token;
                        return Task.CompletedTask;
                    }
                };
            });

        return services;
    }
}
