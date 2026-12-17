using KnowledgeHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KnowledgeHub.Infrastructure.Persistence.Configurations;

internal sealed class DocumentAclConfiguration : IEntityTypeConfiguration<DocumentAcl>
{
    public void Configure(EntityTypeBuilder<DocumentAcl> builder)
    {
        builder.ToTable("document_acl");
        builder.Property(acl => acl.PrincipalType).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(acl => acl.Permission).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.HasIndex(acl => new { acl.DocumentId, acl.PrincipalType, acl.PrincipalId, acl.Permission }).IsUnique();
        builder.HasIndex(acl => acl.TenantId);
        builder.HasOne<Document>()
            .WithMany()
            .HasForeignKey(acl => acl.DocumentId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(acl => acl.TenantId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
