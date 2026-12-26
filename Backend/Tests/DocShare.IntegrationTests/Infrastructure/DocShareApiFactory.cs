using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Testcontainers.PostgreSql;

namespace DocShare.IntegrationTests.Infrastructure;

/// <summary>Hosts the real API in memory against a throwaway PostgreSQL container, with the same migrations and seeder as production.</summary>
public sealed class DocShareApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string SeededEmail = "seeded@tests.local";
    public const string SeededPassword = "Tests-Pass-1";

    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .WithDatabase("docshare_tests")
        .Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration(configuration => configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = _database.GetConnectionString(),
            ["Jwt:Key"] = "integration-tests-only-signing-key-0123456789",
            // Every test calls from the same address.
            ["RateLimiting:SignInPerMinute"] = "100000",
            ["SeedUsers:0:FullName"] = "Seeded User",
            ["SeedUsers:0:Email"] = SeededEmail,
            ["SeedUsers:0:Password"] = SeededPassword
        }));
    }

    public Task InitializeAsync() => _database.StartAsync();

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await _database.DisposeAsync();
    }
}

/// <summary>All API tests share one container and one app instance; each test signs up its own users.</summary>
[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<DocShareApiFactory>
{
    public const string Name = "Api";
}
