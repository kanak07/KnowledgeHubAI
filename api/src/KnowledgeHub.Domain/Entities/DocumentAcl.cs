using KnowledgeHub.Domain.Enums;

namespace KnowledgeHub.Domain.Entities;

public sealed class DocumentAcl
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid DocumentId { get; set; }

    public PrincipalType PrincipalType { get; set; }

    public Guid PrincipalId { get; set; }

    public DocumentPermission Permission { get; set; }
}
