using DocShare.WebApi.Seeders;

namespace DocShare.WebApi.Extensions;

public static class DatabaseSeeder
{
    public static void Seed(this WebApplication app)
    {
        app.SeedUsers();
    }
}
