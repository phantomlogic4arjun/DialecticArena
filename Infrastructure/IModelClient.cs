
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

    Task StreamAsync(
        string model,
        string systemPrompt,
        string userPrompt,
        Func<string, Task> onChunk,
        CancellationToken cancellationToken = default,
        int maxTokens = 150
    );
}

