# 0001 — Column tenancy and a purpose-built user table

## Status

Accepted

## Context

Phase 1 needs tenant isolation and authentication before documents, retrieval, or agents exist. The blueprint calls for tenant-scoped rows and JWT access tokens with rotating refresh tokens.

## Decision

Every tenant-owned table carries `tenant_id`. `KnowledgeHubDbContext` applies an EF Core global query filter from the tenant id on the request. Login, registration, and refresh lookup opt out with `IgnoreQueryFilters()` because they run before a tenant is selected. An unresolved tenant id is `Guid.Empty`, so a forgotten filter returns no rows.

Users are our own `users` table, not the ASP.NET Identity schema. Passwords are hashed with ASP.NET Core's `PasswordHasher`. Email is stored lowercase and is unique across tenants so login does not have to ask which organization. The first user created with a tenant is `Admin`.

Refresh tokens are stored as SHA-256 hashes. Each refresh revokes the presented token and issues a new one. Presenting a revoked token revokes every active token for that user.

## Consequences

Cross-tenant queries must be explicit. A later platform-admin role will need its own bypass, not a missing filter. Postgres row-level security can sit in front of this later without changing the model. Document upload and retrieval must keep using the same tenant filter so ACL checks cannot see another tenant's rows.
