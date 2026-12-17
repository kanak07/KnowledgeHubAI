using FluentValidation;
using KnowledgeHub.Application.Abstractions;
using KnowledgeHub.Application.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace KnowledgeHub.Application.Auth;

public sealed record LoginCommand(string Email, string Password) : IRequest<AuthResponse>;

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(command => command.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(command => command.Password).NotEmpty();
    }
}

public sealed class LoginCommandHandler : IRequestHandler<LoginCommand, AuthResponse>
{
    private readonly IApplicationDbContext _db;
    private readonly IPasswordHasher _passwords;
    private readonly ITokenService _tokens;

    public LoginCommandHandler(IApplicationDbContext db, IPasswordHasher passwords, ITokenService tokens)
    {
        _db = db;
        _passwords = passwords;
        _tokens = tokens;
    }

    public async Task<AuthResponse> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _db.Users
            .IgnoreQueryFilters()
            .Include(candidate => candidate.Tenant)
            .SingleOrDefaultAsync(candidate => candidate.Email == email, cancellationToken);

        if (user is null || !_passwords.Verify(user.PasswordHash, request.Password))
        {
            throw new AppException(401, "Unauthorized", "Invalid email or password.");
        }

        return await AuthTokenIssuer.IssueAsync(
            _db,
            _tokens,
            user,
            user.Tenant.Name,
            DateTimeOffset.UtcNow,
            cancellationToken);
    }
}
