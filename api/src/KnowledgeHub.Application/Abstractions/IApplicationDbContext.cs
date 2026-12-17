using KnowledgeHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace KnowledgeHub.Application.Abstractions;

public interface IApplicationDbContext
{
    DbSet<Tenant> Tenants { get; }

    DbSet<User> Users { get; }

    DbSet<RefreshToken> RefreshTokens { get; }

    DbSet<Document> Documents { get; }

    DbSet<DocumentAcl> DocumentAcls { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
