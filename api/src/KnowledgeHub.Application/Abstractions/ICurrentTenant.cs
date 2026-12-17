namespace KnowledgeHub.Application.Abstractions;

public interface ICurrentTenant
{
    Guid TenantId { get; }
}
