using KnowledgeHub.Domain.Entities;

namespace KnowledgeHub.Application.Abstractions;

public interface ITokenService
{
    string CreateAccessToken(User user, DateTimeOffset now);

    DateTimeOffset GetAccessTokenExpiresAt(DateTimeOffset now);

    string CreateRefreshToken();

    string HashRefreshToken(string refreshToken);

    DateTimeOffset GetRefreshTokenExpiresAt(DateTimeOffset now);
}
