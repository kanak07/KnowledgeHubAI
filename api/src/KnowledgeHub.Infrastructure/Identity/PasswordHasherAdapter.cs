using KnowledgeHub.Application.Abstractions;
using KnowledgeHub.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace KnowledgeHub.Infrastructure.Identity;

public sealed class PasswordHasherAdapter : IPasswordHasher
{
    private readonly PasswordHasher<User> _inner = new();

    public string Hash(string password) => _inner.HashPassword(user: null!, password);

    public bool Verify(string passwordHash, string password)
    {
        var result = _inner.VerifyHashedPassword(user: null!, passwordHash, password);
        return result is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
    }
}
