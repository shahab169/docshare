using DocShare.Infrastructure.Persistence;
using DocShare.WebApi.Helpers;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace DocShare.WebApi.Extensions;

public static class DatabaseStartup
{
    private const int MaxAttempts = 10;
    private static readonly TimeSpan Delay = TimeSpan.FromSeconds(3);

    /// <summary>
    /// Updates the tables and adds the demo accounts. A database that is still starting, or too busy to answer, is
    /// tried again; a real mistake such as a wrong password stops the API at once.
    /// </summary>
    public static async Task PrepareDatabaseAsync(this WebApplication app)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                using var scope = app.Services.CreateScope();
                await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
                app.Seed();
                return;
            }
            catch (Exception exception) when (attempt < MaxAttempts && DatabaseFailure.IsTemporary(exception))
            {
                Log.Warning("The database isn't answering yet ({Reason}). Attempt {Attempt} of {MaxAttempts}.",
                    exception.GetBaseException().Message, attempt, MaxAttempts);
                await Task.Delay(Delay);
            }
        }
    }
}
