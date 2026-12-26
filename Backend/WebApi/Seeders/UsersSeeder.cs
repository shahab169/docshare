using DocShare.Application.Config;
using DocShare.Application.Helpers;
using DocShare.Core.Domain.Entities;
using DocShare.Infrastructure.Persistence;

namespace DocShare.WebApi.Seeders;

public static class UsersSeeder
{
    /// <summary>Creates the accounts in the SeedUsers configuration section that do not exist yet. Existing accounts are never changed.</summary>
    public static void SeedUsers(this WebApplication app)
    {
        var seeds = app.Configuration.GetSection("SeedUsers").Get<List<SeedUserConfig>>() ?? [];
        using var scope = app.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        foreach (var seed in seeds)
        {
            var email = User.NormalizeEmail(seed.Email);
            if (context.Users.Any(user => user.Email == email))
                continue;

            context.Users.Add(new User
            {
                Id = Guid.NewGuid(),
                FullName = seed.FullName.Trim(),
                Email = email,
                PasswordHash = PasswordHasher.Hash(seed.Password)
            });
        }

        context.SaveChanges();
    }
}
