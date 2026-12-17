using KnowledgeHub.Application.Abstractions;

namespace KnowledgeHub.Infrastructure.Persistence;

public sealed class CurrentTenant : ICurrentTenant
{
    public Guid TenantId { get; private set; }

    public void Set(Guid tenantId) => TenantId = tenantId;
}
