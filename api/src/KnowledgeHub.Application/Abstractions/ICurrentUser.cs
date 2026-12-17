namespace KnowledgeHub.Application.Abstractions;

public interface ICurrentUser
{
    Guid? UserId { get; }
}
