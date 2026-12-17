using FluentValidation;
using KnowledgeHub.Application.Abstractions;
using KnowledgeHub.Application.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace KnowledgeHub.Application.Auth;

public sealed record RefreshTokenCommand(string RefreshToken) : IRequest<AuthResponse>;

public sealed class RefreshTokenCommandValidator : AbstractValidator<RefreshTokenCommand>
{
    public RefreshTokenCommandValidator()
    {
        RuleFor(command => command.RefreshToken).NotEmpty();
    }
}

public sealed class RefreshTokenCommandHandler : IRequestHandler<RefreshTokenCommand, AuthResponse>
{
    private readonly IApplicationDbContext _db;
    private readonly ITokenService _tokens;

    public RefreshTokenCommandHandler(IApplicationDbContext db, ITokenService tokens)
    {
        _db = db;
        _tokens = tokens;
    }

    public async Task<AuthResponse> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        var hash = _tokens.HashRefreshToken(request.RefreshToken);
        var existing = await _db.RefreshTokens
            .IgnoreQueryFilters()
            .Include(token => token.User)
            .ThenInclude(user => user.Tenant)
            .SingleOrDefaultAsync(token => token.TokenHash == hash, cancellationToken);

        if (existing is null || existing.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            throw new AppException(401, "Unauthorized", "Invalid or expired refresh token.");
        }

        if (existing.RevokedAt is not null)
        {
            await RevokeActiveTokensAsync(existing.UserId, cancellationToken);
            throw new AppException(401, "Unauthorized", "Invalid or expired refresh token.");
        }

        existing.RevokedAt = DateTimeOffset.UtcNow;
        return await AuthTokenIssuer.IssueAsync(
            _db,
            _tokens,
            existing.User,
            existing.User.Tenant.Name,
            DateTimeOffset.UtcNow,
            cancellationToken);
    }

    private async Task RevokeActiveTokensAsync(Guid userId, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var activeTokens = await _db.RefreshTokens
            .IgnoreQueryFilters()
            .Where(token => token.UserId == userId && token.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var token in activeTokens)
        {
            token.RevokedAt = now;
        }

        await _db.SaveChangesAsync(cancellationToken);
    }
}
