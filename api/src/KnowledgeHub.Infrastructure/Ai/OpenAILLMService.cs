using System.Text.Json.Serialization;
using KnowledgeHub.Application.Abstractions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace KnowledgeHub.Infrastructure.Ai;

public sealed class OpenAILLMService : ILLMService
{
    private const string ProviderName = "OpenAI";

    private readonly HttpClient _http;
    private readonly string _model;
    private readonly ILogger<OpenAILLMService> _logger;

    public OpenAILLMService(HttpClient http, IOptions<LlmOptions> options, ILogger<OpenAILLMService> logger)
    {
        _http = http;
        _model = options.Value.OpenAI.Model;
        _logger = logger;
    }

    public async Task<string> GenerateResponseAsync(string prompt, CancellationToken cancellationToken = default)
    {
        var request = new ChatCompletionRequest(_model, [new ChatMessage("user", prompt)]);

        var body = await LlmHttp.PostJsonAsync<ChatCompletionRequest, ChatCompletionResponse>(
            _http, "chat/completions", request, ProviderName, _logger, cancellationToken);
        var text = body?.Choices?.FirstOrDefault()?.Message?.Content;
        return string.IsNullOrWhiteSpace(text) ? throw LlmHttp.EmptyResponse(ProviderName) : text;
    }

    private sealed record ChatCompletionRequest(
        [property: JsonPropertyName("model")] string Model,
        [property: JsonPropertyName("messages")] IReadOnlyList<ChatMessage> Messages);

    private sealed record ChatMessage(
        [property: JsonPropertyName("role")] string Role,
        [property: JsonPropertyName("content")] string? Content);

    private sealed record ChatCompletionResponse(
        [property: JsonPropertyName("choices")] IReadOnlyList<Choice>? Choices);

    private sealed record Choice(
        [property: JsonPropertyName("message")] ChatMessage? Message);
}
