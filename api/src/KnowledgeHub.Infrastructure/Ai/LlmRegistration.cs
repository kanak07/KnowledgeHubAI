using System.Net.Http.Headers;
using KnowledgeHub.Application.Abstractions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace KnowledgeHub.Infrastructure.Ai;

public static class LlmRegistration
{
    public static IServiceCollection AddLlm(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(LlmOptions.SectionName);
        services.Configure<LlmOptions>(section);

        var options = section.Get<LlmOptions>() ?? new LlmOptions();
        var timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);

        // Exactly one provider is wired to ILLMService; switching providers is a config change only.
        switch (options.Provider.Trim().ToLowerInvariant())
        {
            case "ollama":
                services.AddHttpClient<ILLMService, OllamaLLMService>(http =>
                {
                    http.BaseAddress = LlmHttp.BaseAddress(options.Ollama.BaseUrl);
                    http.Timeout = timeout;
                });
                break;

            case "openai":
                var openAiKey = RequireApiKey(options.OpenAI, "OpenAI");
                services.AddHttpClient<ILLMService, OpenAILLMService>(http =>
                {
                    http.BaseAddress = LlmHttp.BaseAddress(options.OpenAI.BaseUrl);
                    http.Timeout = timeout;
                    http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", openAiKey);
                });
                break;

            case "gemini":
                var geminiKey = RequireApiKey(options.Gemini, "Gemini");
                services.AddHttpClient<ILLMService, GeminiLLMService>(http =>
                {
                    http.BaseAddress = LlmHttp.BaseAddress(options.Gemini.BaseUrl);
                    http.Timeout = timeout;
                    http.DefaultRequestHeaders.Add("x-goog-api-key", geminiKey);
                });
                break;

            default:
                throw new InvalidOperationException(
                    $"Unknown Llm:Provider '{options.Provider}'. Use Ollama, OpenAI or Gemini.");
        }

        return services;
    }

    private static string RequireApiKey(LlmProviderOptions provider, string name)
    {
        if (string.IsNullOrWhiteSpace(provider.ApiKey))
        {
            throw new InvalidOperationException(
                $"Llm:{name}:ApiKey is required when Llm:Provider is {name}. Set it with user-secrets or an environment variable.");
        }

        return provider.ApiKey;
    }
}
