
namespace DialecticArena.Infrastructure;

public interface IModelClient
{
    Task<string> GenerateAsync(
        string model,
        string systemPrompt,
        string userPrompt,
        CancellationToken cancellationToken = default);
}
