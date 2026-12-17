using System.Text.Json.Serialization;
using KnowledgeHub.Application.Abstractions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace KnowledgeHub.Infrastructure.Ai;

public sealed class OllamaLLMService : ILLMService
{
    private const string ProviderName = "Ollama";

    private readonly HttpClient _http;
    private readonly string _model;
    private readonly ILogger<OllamaLLMService> _logger;

    public OllamaLLMService(HttpClient http, IOptions<LlmOptions> options, ILogger<OllamaLLMService> logger)
    {
        _http = http;
        _model = options.Value.Ollama.Model;
        _logger = logger;
    }

    public async Task<string> GenerateResponseAsync(string prompt, CancellationToken cancellationToken = default)
    {
        var request = new OllamaChatRequest(
            _model,
            [new ChatMessage("user", prompt)],
            Stream: false);

        var body = await LlmHttp.PostJsonAsync<OllamaChatRequest, OllamaChatResponse>(
            _http, "api/chat", request, ProviderName, _logger, cancellationToken);
        var text = body?.Message?.Content;
        return string.IsNullOrWhiteSpace(text) ? throw LlmHttp.EmptyResponse(ProviderName) : text;
    }

    private sealed record OllamaChatRequest(
        [property: JsonPropertyName("model")] string Model,
        [property: JsonPropertyName("messages")] IReadOnlyList<ChatMessage> Messages,
        [property: JsonPropertyName("stream")] bool Stream);

    private sealed record ChatMessage(
        [property: JsonPropertyName("role")] string Role,
        [property: JsonPropertyName("content")] string Content);

    private sealed record OllamaChatResponse(
        [property: JsonPropertyName("message")] ChatMessage? Message);
}
