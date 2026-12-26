using DocShare.Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DocShare.Infrastructure.Persistence.Configurations;

internal sealed class DocumentConfiguration : IEntityTypeConfiguration<Document>
{
    public void Configure(EntityTypeBuilder<Document> builder)
    {
        builder.Property(document => document.Title).HasMaxLength(Document.TitleMaxLength);
        // Of two saves at the same moment, only the first goes through.
        builder.Property(document => document.Version).HasDefaultValue(1).IsConcurrencyToken();
        builder.HasOne(document => document.Owner)
            .WithMany()
            .HasForeignKey(document => document.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
