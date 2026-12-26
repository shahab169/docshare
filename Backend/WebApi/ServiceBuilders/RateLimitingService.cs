using System.Globalization;
using System.Threading.RateLimiting;
using DocShare.Application.Config;
using DocShare.WebApi.ApiHelpers;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace DocShare.WebApi.ServiceBuilders;

public static class RateLimitingService
{
    public const string SignInPolicy = "sign-in";
    public const string TooManyRequestsMessage = "Too many attempts. Wait a minute and try again.";

    /// <summary>Only endpoints marked with [EnableRateLimiting] are limited.</summary>
    public static IServiceCollection AddRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<RateLimitConfig>()
            .Bind(configuration.GetSection("RateLimiting"))
            .Validate(limits => limits.SignInPerMinute > 0, "RateLimiting:SignInPerMinute must be above 0.")
            .ValidateOnStart();

        // Behind a proxy on the same machine, the caller's address is in X-Forwarded-For. A proxy on another machine
        // must be added to KnownProxies, or all its visitors share one limit.
        services.Configure<ForwardedHeadersOptions>(options => options.ForwardedHeaders = ForwardedHeaders.XForwardedFor);

        services.AddRateLimiter(options =>
        {
            options.AddPolicy(SignInPolicy, context => PerIpAddress(context, limits => limits.SignInPerMinute));
            options.OnRejected = WriteTooManyRequestsAsync;
        });
        return services;
    }

    #region Private helpers

    private static RateLimitPartition<string> PerIpAddress(HttpContext context, Func<RateLimitConfig, int> limit)
    {
        var limits = context.RequestServices.GetRequiredService<IOptions<RateLimitConfig>>().Value;
        var ipAddress = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(ipAddress, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = limit(limits),
            Window = TimeSpan.FromMinutes(1)
        });
    }

    private static async ValueTask WriteTooManyRequestsAsync(OnRejectedContext rejected, CancellationToken cancellationToken)
    {
        var context = rejected.HttpContext;
        context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        if (rejected.Lease.TryGetMetadata(MetadataName.RetryAfter, out var wait))
            context.Response.Headers.RetryAfter = Math.Ceiling(wait.TotalSeconds).ToString(CultureInfo.InvariantCulture);

        var error = new ErrorObject(TooManyRequestsMessage, "Too many requests", "TooManyRequests", showToast: false);
        await context.Response.WriteAsJsonAsync(new ApiResponseObject(error), cancellationToken);
    }

    #endregion
}
