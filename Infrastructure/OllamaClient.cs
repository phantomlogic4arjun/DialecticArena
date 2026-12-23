

using System.Net.Http.Json;
using System.Text.Json;
using DialecticArena.Models;

namespace DialecticArena.Infrastructure;

public class OllamaClient : IModelClient
{
    private readonly HttpClient _httpClient;

    private const string OllamaUrl =
        "http://localhost:11434/api/chat";

    public OllamaClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<string> GenerateAsync(
        string model,
        string systemPrompt,
        string userPrompt,
        CancellationToken cancellationToken = default,
        int maxTokens = 150,
        JsonElement? format = null)
    {
        var request = new
        {
            model,
            messages = new[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = userPrompt }
            },
            think = false,
            stream = false,
            format,
            options = new
            {
                num_predict = maxTokens
            }
        };

        using var response = await _httpClient.PostAsJsonAsync(
            OllamaUrl,
            request,
            cancellationToken);

        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<OllamaResponse>(
            cancellationToken: cancellationToken);

        return result?.Message?.Content ?? "";
    }

    public async Task StreamAsync(
        string model,
        string systemPrompt,
        string userPrompt,
        Func<string, Task> onChunk,
        CancellationToken cancellationToken = default,
        int maxTokens = 150)
    {
        var requestBody = new
        {
            model,
            messages = new[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = userPrompt }
            },
            think = false,
            stream = true,
            options = new
            {
                num_predict = maxTokens
            }
        };

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            OllamaUrl)
        {
            Content = JsonContent.Create(requestBody)
        };

        using var response = await _httpClient.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync(
                cancellationToken);

            throw new HttpRequestException(
                $"Ollama request failed ({(int)response.StatusCode}): {errorBody}");
        }

        await using var stream = await response.Content.ReadAsStreamAsync(
            cancellationToken);

        using var reader = new StreamReader(stream);

        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            using var document = JsonDocument.Parse(line);
            var root = document.RootElement;

            if (root.TryGetProperty("error", out var error))
            {
                throw new InvalidOperationException(error.GetString());
            }

            if (root.TryGetProperty("message", out var message) &&
                message.TryGetProperty("content", out var content))
            {
                var chunk = content.GetString();

                if (!string.IsNullOrEmpty(chunk))
                {
                    await onChunk(chunk);
                }
            }

            if (root.TryGetProperty("done", out var done) &&
                done.GetBoolean())
            {
                break;
            }
        }
    }
}
