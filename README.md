# KnowledgeHub

Multi-tenant knowledge platform: documents, RAG chat, and agents. The API is a .NET 8 modular monolith. The web app is Next.js.

## Status

Phase 0 is done (Compose, solution layout, health check wired to the home page).

Phase 1 is in progress. Tenants, users, refresh tokens, documents, and document ACL are in Postgres. Register, login, rotating refresh tokens, and `GET /api/auth/me` work. Document upload is next.

## Run locally

1. Start Postgres, MinIO, and pgAdmin:

```bash
docker compose -f docker/docker-compose.yml up -d
```

2. Start the API (applies EF migrations in Development):

```bash
dotnet run --project api/src/KnowledgeHub.Api
```

Swagger: http://localhost:5150/swagger

3. Start the web app:

```bash
cd web
npm install
npm run dev
```

Home page: http://localhost:3000

Local Postgres credentials live in `docker/docker-compose.yml`. The development JWT signing key is only in `appsettings.Development.json`.

## Auth

| Method | Path | Purpose |
|---|---|---|
| POST | `/api/auth/register` | Create a tenant and its first admin |
| POST | `/api/auth/login` | Issue an access token and a refresh token |
| POST | `/api/auth/refresh` | Rotate the refresh token |
| GET | `/api/auth/me` | Current user (Bearer access token) |

Register body: `{ "tenantName", "email", "password" }`. Password needs 8+ characters, a letter, and a digit. Reusing a revoked refresh token revokes the rest of that user's sessions.
