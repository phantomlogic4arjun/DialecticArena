
using System.Text.Json;

namespace DialecticArena.Api;

public static class ModelEndpoints
{
    // Only these two local models are exposed.
    private static readonly Dictionary<string, string> AllowedOllamaModels =
        new()
        {
            ["qwen3:8b"] = "Qwen 3 8B",
            ["gemma3:4b"] = "Gemma 3 4B"
        };

    // Only these two OpenRouter models are exposed.
    private static readonly Dictionary<string, string> AllowedOpenRouterModels =
        new()
        {
            ["openai/gpt-oss-120b"] = "GPT-OSS 120B",
            ["deepseek/deepseek-v4.1-flash-1214"] = "DeepSeek Flash"
        };

    public static void MapModelEndpoints(this WebApplication app)
    {
        // ------------------------------------------
        // GET /api/models/ollama
        // ------------------------------------------

        app.MapGet("/api/models/ollama", async (
            IHttpClientFactory factory,
            CancellationToken cancellationToken) =>
        {
            try
            {
                var client = factory.CreateClient("OllamaCatalog");

                using var response = await client.GetAsync(
                    "api/tags",
                    cancellationToken);

                response.EnsureSuccessStatusCode();

                using var document = JsonDocument.Parse(
                    await response.Content.ReadAsStringAsync(
                        cancellationToken));

                var models = document.RootElement
                    .GetProperty("models")
                    .EnumerateArray()
                    .Select(model =>
                        model.GetProperty("name").GetString())
                    .Where(name =>
                        !string.IsNullOrWhiteSpace(name) &&
                        AllowedOllamaModels.ContainsKey(name))
                    .Select(name => new
                    {
                        id = name,
                        name = AllowedOllamaModels[name!]
                    })
                    .OrderBy(model => model.name)
                    .ToArray();

                return Results.Ok(models);
            }
            catch (HttpRequestException)
            {
                return Results.Problem(
                    "Could not connect to local Ollama. Make sure Ollama is running.",
                    statusCode: 503);
            }
        });

        // ------------------------------------------
        // GET /api/models/openrouter
        // ------------------------------------------

        app.MapGet("/api/models/openrouter", async (
            IHttpClientFactory factory,
            CancellationToken cancellationToken) =>
        {
            try
            {
                var client = factory.CreateClient("OpenRouterCatalog");

                using var response = await client.GetAsync(
                    "models",
                    cancellationToken);

                response.EnsureSuccessStatusCode();

                using var document = JsonDocument.Parse(
                    await response.Content.ReadAsStringAsync(
                        cancellationToken));

                var models = document.RootElement
                    .GetProperty("data")
                    .EnumerateArray()
                    .Where(model =>
                    {
                        var id = model.GetProperty("id").GetString();

                        return id != null &&
                            AllowedOpenRouterModels.ContainsKey(id);
                    })
                    .Select(model =>
                    {
                        var id = model.GetProperty("id").GetString();

                        var contextLength =
                            model.TryGetProperty(
                                "context_length",
                                out var context)
                                ? context.GetInt32()
                                : (int?)null;

                        string? promptPrice = null;
                        string? completionPrice = null;

                        if (model.TryGetProperty(
                            "pricing",
                            out var pricing))
                        {
                            if (pricing.TryGetProperty(
                                "prompt",
                                out var prompt))
                            {
                                promptPrice = prompt.GetString();
                            }

                            if (pricing.TryGetProperty(
                                "completion",
                                out var completion))
                            {
                                completionPrice = completion.GetString();
                            }
                        }

                        return new
                        {
                            id,
                            name = AllowedOpenRouterModels[id!],
                            contextLength,
                            promptPrice,
                            completionPrice
                        };
                    })
                    .OrderBy(model =>
                        Array.IndexOf(
                            AllowedOpenRouterModels.Keys.ToArray(),
                            model.id))
                    .ToArray();

                return Results.Ok(models);
            }
            catch (HttpRequestException)
            {
                return Results.Problem(
                    "Could not retrieve the OpenRouter model catalogue.",
                    statusCode: 502);
            }
        });
    }
}
