using System.Text.Json;

namespace DialecticArena.Infrastructure;

public interface IModelClient
{
    Task<string> GenerateAsync(
        string model,
        string systemPrompt,
        string userPrompt,
        CancellationToken cancellationToken = default,
        int maxTokens = 150,
        JsonElement? format = null
    );
}
