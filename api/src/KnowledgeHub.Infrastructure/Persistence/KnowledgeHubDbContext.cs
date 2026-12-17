using KnowledgeHub.Application.Abstractions;
using KnowledgeHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace KnowledgeHub.Infrastructure.Persistence;

public sealed class KnowledgeHubDbContext : DbContext, IApplicationDbContext
{
    private readonly ICurrentTenant _currentTenant;

    public KnowledgeHubDbContext(DbContextOptions<KnowledgeHubDbContext> options, ICurrentTenant currentTenant)
        : base(options)
    {
        _currentTenant = currentTenant;
    }

    private Guid CurrentTenantId => _currentTenant.TenantId;

    public DbSet<Tenant> Tenants => Set<Tenant>();

    public DbSet<User> Users => Set<User>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<Document> Documents => Set<Document>();

    public DbSet<DocumentAcl> DocumentAcls => Set<DocumentAcl>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("vector");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(KnowledgeHubDbContext).Assembly);

        modelBuilder.Entity<User>().HasQueryFilter(user => user.TenantId == CurrentTenantId);
        modelBuilder.Entity<RefreshToken>().HasQueryFilter(token => token.TenantId == CurrentTenantId);
        modelBuilder.Entity<Document>().HasQueryFilter(document => document.TenantId == CurrentTenantId);
        modelBuilder.Entity<DocumentAcl>().HasQueryFilter(acl => acl.TenantId == CurrentTenantId);
    }
}
