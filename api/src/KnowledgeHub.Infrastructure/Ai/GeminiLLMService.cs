using System.Text.Json.Serialization;
using KnowledgeHub.Application.Abstractions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace KnowledgeHub.Infrastructure.Ai;

public sealed class GeminiLLMService : ILLMService
{
    private const string ProviderName = "Gemini";

    private readonly HttpClient _http;
    private readonly string _model;
    private readonly ILogger<GeminiLLMService> _logger;

    public GeminiLLMService(HttpClient http, IOptions<LlmOptions> options, ILogger<GeminiLLMService> logger)
    {
        _http = http;
        _model = options.Value.Gemini.Model;
        _logger = logger;
    }

    public async Task<string> GenerateResponseAsync(string prompt, CancellationToken cancellationToken = default)
    {
        var request = new GenerateContentRequest([new Content("user", [new Part(prompt)])]);

        var body = await LlmHttp.PostJsonAsync<GenerateContentRequest, GenerateContentResponse>(
            _http,
            $"models/{Uri.EscapeDataString(_model)}:generateContent",
            request,
            ProviderName,
            _logger,
            cancellationToken);

        // Gemini answers 200 with no candidates when a prompt is blocked by its safety filters.
        var parts = body?.Candidates?.FirstOrDefault()?.Content?.Parts;
        var text = parts is null ? null : string.Concat(parts.Select(part => part.Text));
        return string.IsNullOrWhiteSpace(text) ? throw LlmHttp.EmptyResponse(ProviderName) : text;
    }

    private sealed record GenerateContentRequest(
        [property: JsonPropertyName("contents")] IReadOnlyList<Content> Contents);

    private sealed record Content(
        [property: JsonPropertyName("role")] string? Role,
        [property: JsonPropertyName("parts")] IReadOnlyList<Part>? Parts);

    private sealed record Part(
        [property: JsonPropertyName("text")] string? Text);

    private sealed record GenerateContentResponse(
        [property: JsonPropertyName("candidates")] IReadOnlyList<Candidate>? Candidates);

    private sealed record Candidate(
        [property: JsonPropertyName("content")] Content? Content);
}
