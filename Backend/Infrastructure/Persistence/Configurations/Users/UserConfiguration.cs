using DocShare.Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DocShare.Infrastructure.Persistence.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.Property(user => user.FullName).HasMaxLength(100);
        builder.Property(user => user.Email).HasMaxLength(256);
        // UserRepository.TryAddAsync recognises a violation by the index name.
        builder.HasIndex(user => user.Email).IsUnique().HasDatabaseName(AppDbContext.UserEmailIndex);
    }
}
