using System.Net.Http.Json;
using KnowledgeHub.Application.Common;
using Microsoft.Extensions.Logging;

namespace KnowledgeHub.Infrastructure.Ai;

internal static class LlmHttp
{
    // HttpClient drops the last path segment of a base address without a trailing slash,
    // so "https://api.openai.com/v1" + "chat/completions" would lose the "/v1".
    public static Uri BaseAddress(string baseUrl) => new(baseUrl.TrimEnd('/') + "/");

    public static async Task<TResponse?> PostJsonAsync<TRequest, TResponse>(
        HttpClient http,
        string path,
        TRequest request,
        string provider,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        HttpResponseMessage response;
        try
        {
            response = await http.PostAsJsonAsync(path, request, cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            logger.LogError(exception, "{Provider} could not be reached", provider);
            throw new AppException(502, "AI provider error", $"The {provider} provider could not be reached.");
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            // Our token was not cancelled, so this is HttpClient.Timeout firing, not the caller giving up.
            logger.LogError(exception, "{Provider} request timed out", provider);
            throw new AppException(504, "AI provider timeout", $"The {provider} provider did not respond in time.");
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                logger.LogError(
                    "{Provider} request failed with {StatusCode}: {Body}",
                    provider,
                    (int)response.StatusCode,
                    body.Length > 2000 ? body[..2000] : body);

                // Provider error bodies can contain account details, so clients only get a generic message.
                throw new AppException(502, "AI provider error", $"The {provider} provider returned an error.");
            }

            return await response.Content.ReadFromJsonAsync<TResponse>(cancellationToken);
        }
    }

    public static AppException EmptyResponse(string provider) =>
        new(502, "AI provider error", $"The {provider} provider returned no content.");
}
