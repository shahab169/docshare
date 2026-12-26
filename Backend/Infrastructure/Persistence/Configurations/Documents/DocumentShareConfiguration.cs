using DocShare.Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DocShare.Infrastructure.Persistence.Configurations;

internal sealed class DocumentShareConfiguration : IEntityTypeConfiguration<DocumentShare>
{
    public void Configure(EntityTypeBuilder<DocumentShare> builder)
    {
        builder.Property(share => share.Permission).HasConversion<string>().HasMaxLength(10);
        builder.HasOne(share => share.Document)
            .WithMany(document => document.Shares)
            .HasForeignKey(share => share.DocumentId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(share => share.User)
            .WithMany()
            .HasForeignKey(share => share.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        // DocumentRepository.TryAddShareAsync recognises a violation by the index name.
        builder.HasIndex(share => new { share.DocumentId, share.UserId })
            .IsUnique()
            .HasDatabaseName(AppDbContext.DocumentShareIndex);
    }
}
