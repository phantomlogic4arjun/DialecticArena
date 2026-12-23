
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
                new
                {
                    role = "system",
                    content = systemPrompt
                },
                new
                {
                    role = "user",
                    content = userPrompt
                }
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
}