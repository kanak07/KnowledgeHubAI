using KnowledgeHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KnowledgeHub.Infrastructure.Persistence.Configurations;

internal sealed class DocumentConfiguration : IEntityTypeConfiguration<Document>
{
    public void Configure(EntityTypeBuilder<Document> builder)
    {
        builder.ToTable("documents");
        builder.Property(document => document.Title).HasMaxLength(500).IsRequired();
        builder.Property(document => document.StorageKey).HasMaxLength(1024).IsRequired();
        builder.Property(document => document.MimeType).HasMaxLength(127).IsRequired();
        builder.Property(document => document.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.HasIndex(document => new { document.TenantId, document.CreatedAt });
        builder.HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(document => document.TenantId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(document => document.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
