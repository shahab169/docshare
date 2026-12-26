using DocShare.Application.Common;
using DocShare.Core.Domain.Common;
using DocShare.Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DocShare.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    /// <summary>The unique index that keeps emails unique.</summary>
    public const string UserEmailIndex = "IX_Users_Email";

    /// <summary>The unique index that keeps a person from being given the same document twice.</summary>
    public const string DocumentShareIndex = "IX_DocumentShares_DocumentId_UserId";

    private readonly ICurrentUser _currentUser;

    public AppDbContext(DbContextOptions<AppDbContext> options, ICurrentUser currentUser) : base(options)
    {
        _currentUser = currentUser;
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<DocumentShare> DocumentShares => Set<DocumentShare>();

    // One class per entity, in Configurations/.
    protected override void OnModelCreating(ModelBuilder modelBuilder)
        => modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        SetAuditFields();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        SetAuditFields();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void SetAuditFields()
    {
        var utcNow = DateTime.UtcNow;
        foreach (var entry in ChangeTracker.Entries().ToList())
        {
            if (entry.State == EntityState.Added && entry.Metadata.FindProperty("CreatedAt") != null)
                entry.Property("CreatedAt").CurrentValue = utcNow;

            if (entry is { State: EntityState.Modified, Entity: ILogUpdated updated })
            {
                updated.UpdatedAt = utcNow;
                updated.UpdatedBy = _currentUser.UserId;
            }
        }
    }
}
