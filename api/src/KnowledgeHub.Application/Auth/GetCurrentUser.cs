using KnowledgeHub.Application.Abstractions;
using KnowledgeHub.Application.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace KnowledgeHub.Application.Auth;

public sealed record GetCurrentUserQuery : IRequest<UserResponse>;

public sealed class GetCurrentUserQueryHandler : IRequestHandler<GetCurrentUserQuery, UserResponse>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _currentUser;

    public GetCurrentUserQueryHandler(IApplicationDbContext db, ICurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<UserResponse> Handle(GetCurrentUserQuery request, CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not Guid userId)
        {
            throw new AppException(401, "Unauthorized", "Authentication is required.");
        }

        var user = await _db.Users
            .Include(candidate => candidate.Tenant)
            .SingleOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken);

        if (user is null)
        {
            throw new AppException(401, "Unauthorized", "Authentication is required.");
        }

        return new UserResponse(user.Id, user.TenantId, user.Tenant.Name, user.Email, user.Role.ToString());
    }
}
