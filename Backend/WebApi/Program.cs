using DocShare.Application;
using DocShare.Infrastructure;
using DocShare.WebApi;
using DocShare.WebApi.Extensions;
using DocShare.WebApi.Hubs;
using DocShare.WebApi.Middlewares;
using Scalar.AspNetCore;
using Serilog;

Log.Logger = new LoggerConfiguration().WriteTo.Console().CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);
    builder.Host.UseSerilog((context, configuration) => configuration
        .MinimumLevel.Information()
        .WriteTo.Console()
        .Enrich.FromLogContext()
        .ReadFrom.Configuration(context.Configuration));

    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);
    builder.Services.AddWebApi(builder.Configuration);

    var app = builder.Build();

    await app.PrepareDatabaseAsync();

    app.UseForwardedHeaders();
    app.UseCors();
    app.UseMiddleware<GlobalExceptionHandlerMiddleware>();
    app.UseFrontendFiles();
    app.UseRateLimiter();
    app.UseAuthentication();
    app.UseMiddleware<AuthMiddleware>();
    app.MapHealthChecks("/health");
    app.MapControllers();
    app.MapHub<DocumentHub>(SignalRConstants.HubPath, options => options.CloseOnAuthenticationExpiration = true);
    app.MapOpenApi();
    app.MapScalarApiReference();
    app.MapFrontendPages();
    app.Run();
}
// EF tooling (dotnet ef) stops the host on purpose after reading the model; that is not a crash.
catch (Exception exception) when (exception is not HostAbortedException)
{
    Log.Fatal(exception, "Application terminated unexpectedly during startup");
    throw;
}
finally
{
    Log.CloseAndFlush();
}

// Lets the integration tests host the API in memory with WebApplicationFactory<Program>.
public partial class Program;
