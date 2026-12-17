using FluentValidation;
using KnowledgeHub.Application.Abstractions;
using KnowledgeHub.Application.Common;
using KnowledgeHub.Domain.Entities;
using KnowledgeHub.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace KnowledgeHub.Application.Auth;

public sealed record RegisterCommand(string TenantName, string Email, string Password) : IRequest<AuthResponse>;

public sealed class RegisterCommandValidator : AbstractValidator<RegisterCommand>
{
    public RegisterCommandValidator()
    {
        RuleFor(command => command.TenantName).NotEmpty().MaximumLength(200);
        RuleFor(command => command.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(command => command.Password)
            .NotEmpty()
            .MinimumLength(8)
            .Matches("[A-Za-z]").WithMessage("Password must contain a letter.")
            .Matches("[0-9]").WithMessage("Password must contain a digit.");
    }
}

public sealed class RegisterCommandHandler : IRequestHandler<RegisterCommand, AuthResponse>
{
    private readonly IApplicationDbContext _db;
    private readonly IPasswordHasher _passwords;
    private readonly ITokenService _tokens;

    public RegisterCommandHandler(IApplicationDbContext db, IPasswordHasher passwords, ITokenService tokens)
    {
        _db = db;
        _passwords = passwords;
        _tokens = tokens;
    }

    public async Task<AuthResponse> Handle(RegisterCommand request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var emailTaken = await _db.Users
            .IgnoreQueryFilters()
            .AnyAsync(user => user.Email == email, cancellationToken);

        if (emailTaken)
        {
            throw new AppException(409, "Conflict", "An account with this email already exists.");
        }

        var now = DateTimeOffset.UtcNow;
        var tenant = new Tenant
        {
            Id = Guid.NewGuid(),
            Name = request.TenantName.Trim(),
            Plan = "free",
            CreatedAt = now
        };
        var user = new User
        {
            Id = Guid.NewGuid(),
            TenantId = tenant.Id,
            Tenant = tenant,
            Email = email,
            PasswordHash = _passwords.Hash(request.Password),
            Role = UserRole.Admin,
            CreatedAt = now
        };

        _db.Tenants.Add(tenant);
        _db.Users.Add(user);

        try
        {
            return await AuthTokenIssuer.IssueAsync(_db, _tokens, user, tenant.Name, now, cancellationToken);
        }
        catch (DbUpdateException exception) when (DbExceptions.IsUniqueViolation(exception))
        {
            throw new AppException(409, "Conflict", "An account with this email already exists.");
        }
    }
}
