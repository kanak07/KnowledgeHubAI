namespace KnowledgeHub.Application.Abstractions;

public interface ILLMService
{
    Task<string> GenerateResponseAsync(
        string prompt,
        CancellationToken cancellationToken = default);
}
