using System.Net;
using System.Text;
using System.Text.Json;
using KnowledgeHub.Application.Abstractions;
using KnowledgeHub.Application.Common;
using KnowledgeHub.Infrastructure.Ai;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace KnowledgeHub.UnitTests;

public class LlmProviderTests
{
    private static readonly IOptions<LlmOptions> Options = Microsoft.Extensions.Options.Options.Create(new LlmOptions
    {
        Ollama = { BaseUrl = "http://ollama.test", Model = "llama-test" },
        OpenAI = { BaseUrl = "https://openai.test/v1", Model = "gpt-test" },
        Gemini = { BaseUrl = "https://gemini.test/v1beta", Model = "gemini-test" }
    });

    [Fact]
    public async Task Ollama_posts_chat_request_and_reads_message_content()
    {
        var handler = new StubHandler("""{"message":{"role":"assistant","content":"hi from ollama"}}""");
        var service = new OllamaLLMService(Client(handler, "http://ollama.test"), Options, NullLogger<OllamaLLMService>.Instance);

        var text = await service.GenerateResponseAsync("hello");

        Assert.Equal("hi from ollama", text);
        Assert.Equal("http://ollama.test/api/chat", handler.RequestUri);
        using var body = JsonDocument.Parse(handler.RequestBody!);
        Assert.Equal("llama-test", body.RootElement.GetProperty("model").GetString());
        Assert.False(body.RootElement.GetProperty("stream").GetBoolean());
        Assert.Equal("hello", body.RootElement.GetProperty("messages")[0].GetProperty("content").GetString());
    }

    [Fact]
    public async Task OpenAI_keeps_the_v1_path_and_reads_first_choice()
    {
        var handler = new StubHandler("""{"choices":[{"message":{"role":"assistant","content":"hi from openai"}}]}""");
        var service = new OpenAILLMService(Client(handler, "https://openai.test/v1"), Options, NullLogger<OpenAILLMService>.Instance);

        var text = await service.GenerateResponseAsync("hello");

        Assert.Equal("hi from openai", text);
        Assert.Equal("https://openai.test/v1/chat/completions", handler.RequestUri);
        using var body = JsonDocument.Parse(handler.RequestBody!);
        Assert.Equal("gpt-test", body.RootElement.GetProperty("model").GetString());
        Assert.Equal("hello", body.RootElement.GetProperty("messages")[0].GetProperty("content").GetString());
    }

    [Fact]
    public async Task Gemini_calls_generateContent_and_joins_parts()
    {
        var handler = new StubHandler("""{"candidates":[{"content":{"role":"model","parts":[{"text":"hi "},{"text":"from gemini"}]}}]}""");
        var service = new GeminiLLMService(Client(handler, "https://gemini.test/v1beta"), Options, NullLogger<GeminiLLMService>.Instance);

        var text = await service.GenerateResponseAsync("hello");

        Assert.Equal("hi from gemini", text);
        Assert.Equal("https://gemini.test/v1beta/models/gemini-test:generateContent", handler.RequestUri);
        using var body = JsonDocument.Parse(handler.RequestBody!);
        Assert.Equal("hello", body.RootElement.GetProperty("contents")[0].GetProperty("parts")[0].GetProperty("text").GetString());
    }

    [Fact]
    public async Task Provider_error_becomes_a_502_without_leaking_the_body()
    {
        var handler = new StubHandler("""{"error":"secret account detail"}""", HttpStatusCode.Unauthorized);
        var service = new OpenAILLMService(Client(handler, "https://openai.test/v1"), Options, NullLogger<OpenAILLMService>.Instance);

        var error = await Assert.ThrowsAsync<AppException>(() => service.GenerateResponseAsync("hello"));

        Assert.Equal(502, error.StatusCode);
        Assert.DoesNotContain("secret", error.Message);
    }

    [Fact]
    public async Task Unreachable_provider_becomes_a_502()
    {
        var handler = new ThrowingHandler(new HttpRequestException("connection refused"));
        var service = new OllamaLLMService(Client(handler, "http://ollama.test"), Options, NullLogger<OllamaLLMService>.Instance);

        var error = await Assert.ThrowsAsync<AppException>(() => service.GenerateResponseAsync("hello"));

        Assert.Equal(502, error.StatusCode);
    }

    [Fact]
    public async Task Provider_timeout_becomes_a_504()
    {
        var handler = new ThrowingHandler(new TaskCanceledException("timeout"));
        var service = new OllamaLLMService(Client(handler, "http://ollama.test"), Options, NullLogger<OllamaLLMService>.Instance);

        var error = await Assert.ThrowsAsync<AppException>(() => service.GenerateResponseAsync("hello"));

        Assert.Equal(504, error.StatusCode);
    }

    [Fact]
    public async Task Caller_cancellation_is_not_reported_as_a_timeout()
    {
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        var handler = new ThrowingHandler(new TaskCanceledException("caller cancelled"));
        var service = new OllamaLLMService(Client(handler, "http://ollama.test"), Options, NullLogger<OllamaLLMService>.Instance);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.GenerateResponseAsync("hello", cancelled.Token));
    }

    [Fact]
    public async Task Blocked_gemini_prompt_with_no_candidates_is_an_error()
    {
        var handler = new StubHandler("""{"promptFeedback":{"blockReason":"SAFETY"}}""");
        var service = new GeminiLLMService(Client(handler, "https://gemini.test/v1beta"), Options, NullLogger<GeminiLLMService>.Instance);

        var error = await Assert.ThrowsAsync<AppException>(() => service.GenerateResponseAsync("hello"));

        Assert.Equal(502, error.StatusCode);
    }

    [Theory]
    [InlineData("Ollama", null, typeof(OllamaLLMService))]
    [InlineData("openai", "sk-test", typeof(OpenAILLMService))]
    [InlineData("GEMINI", "g-test", typeof(GeminiLLMService))]
    public void Config_picks_the_provider(string provider, string? apiKey, Type expected)
    {
        var services = Services(provider, apiKey);

        var llm = services.BuildServiceProvider().GetRequiredService<ILLMService>();

        Assert.IsType(expected, llm);
    }

    [Theory]
    [InlineData("OpenAI")]
    [InlineData("Gemini")]
    public void Cloud_provider_without_api_key_fails_at_startup(string provider)
    {
        var error = Assert.Throws<InvalidOperationException>(() => Services(provider, apiKey: null));

        Assert.Contains("ApiKey", error.Message);
    }

    [Fact]
    public void Unknown_provider_fails_at_startup()
    {
        Assert.Throws<InvalidOperationException>(() => Services("Bard", apiKey: null));
    }

    private static HttpClient Client(HttpMessageHandler handler, string baseUrl) =>
        new(handler) { BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/") };

    private static IServiceCollection Services(string provider, string? apiKey)
    {
        var settings = new Dictionary<string, string?>
        {
            ["Llm:Provider"] = provider,
            ["Llm:OpenAI:ApiKey"] = apiKey,
            ["Llm:Gemini:ApiKey"] = apiKey
        };
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddLlm(configuration);
        return services;
    }

    private sealed class ThrowingHandler : HttpMessageHandler
    {
        private readonly Exception _exception;

        public ThrowingHandler(Exception exception)
        {
            _exception = exception;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromException<HttpResponseMessage>(_exception);
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly string _responseBody;
        private readonly HttpStatusCode _status;

        public StubHandler(string responseBody, HttpStatusCode status = HttpStatusCode.OK)
        {
            _responseBody = responseBody;
            _status = status;
        }

        public string? RequestUri { get; private set; }

        public string? RequestBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestUri = request.RequestUri?.ToString();
            RequestBody = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(_status)
            {
                Content = new StringContent(_responseBody, Encoding.UTF8, "application/json")
            };
        }
    }
}
