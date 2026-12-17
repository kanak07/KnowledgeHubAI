using KnowledgeHub.Domain.Enums;

namespace KnowledgeHub.Domain.Entities;

public sealed class Document
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid OwnerId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string StorageKey { get; set; } = string.Empty;

    public string MimeType { get; set; } = string.Empty;

    public DocumentStatus Status { get; set; } = DocumentStatus.Uploading;

    public int Version { get; set; } = 1;

    public long ByteSize { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
