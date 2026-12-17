using KnowledgeHub.Application.Abstractions;
using KnowledgeHub.Domain.Entities;

namespace KnowledgeHub.Application.Auth;

internal static class AuthTokenIssuer
{
    public static async Task<AuthResponse> IssueAsync(
        IApplicationDbContext db,
        ITokenService tokens,
        User user,
        string tenantName,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var refreshToken = tokens.CreateRefreshToken();
        db.RefreshTokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid(),
            TenantId = user.TenantId,
            UserId = user.Id,
            TokenHash = tokens.HashRefreshToken(refreshToken),
            ExpiresAt = tokens.GetRefreshTokenExpiresAt(now),
            CreatedAt = now
        });

        await db.SaveChangesAsync(cancellationToken);

        return new AuthResponse(
            tokens.CreateAccessToken(user, now),
            refreshToken,
            tokens.GetAccessTokenExpiresAt(now),
            new UserResponse(user.Id, user.TenantId, tenantName, user.Email, user.Role.ToString()));
    }
}
