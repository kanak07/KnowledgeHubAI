namespace KnowledgeHub.Application.Auth;

public sealed record AuthResponse(
    string AccessToken,
    string RefreshToken,
    DateTimeOffset AccessTokenExpiresAt,
    UserResponse User);

public sealed record UserResponse(
    Guid Id,
    Guid TenantId,
    string TenantName,
    string Email,
    string Role);
