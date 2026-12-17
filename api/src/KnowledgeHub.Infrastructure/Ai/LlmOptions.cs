namespace KnowledgeHub.Infrastructure.Ai;

public sealed class LlmOptions
{
    public const string SectionName = "Llm";

    public string Provider { get; set; } = "Ollama";

    public int TimeoutSeconds { get; set; } = 120;

    public LlmProviderOptions Ollama { get; set; } = new()
    {
        BaseUrl = "http://localhost:11434",
        Model = "llama3.2"
    };

    public LlmProviderOptions OpenAI { get; set; } = new()
    {
        BaseUrl = "https://api.openai.com/v1",
        Model = "gpt-4o-mini"
    };

    public LlmProviderOptions Gemini { get; set; } = new()
    {
        BaseUrl = "https://generativelanguage.googleapis.com/v1beta",
        Model = "gemini-2.5-flash"
    };
}

public sealed class LlmProviderOptions
{
    public string BaseUrl { get; set; } = string.Empty;

    public string Model { get; set; } = string.Empty;

    public string ApiKey { get; set; } = string.Empty;
}
