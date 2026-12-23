
using DialecticArena.Models;

namespace DialecticArena.Infrastructure;

public class ModelClientResolver
{
    private readonly IModelClient _ollamaClient;
    private readonly IModelClient _openRouterClient;

    public ModelClientResolver(
        IModelClient ollamaClient,
        IModelClient openRouterClient)
    {
        _ollamaClient = ollamaClient;
        _openRouterClient = openRouterClient;
    }

    public (IModelClient Client, string Model) Resolve(
        ModelSelection? selection,
        string defaultModel)
    {
        var provider = selection?.Provider ?? ModelProvider.Ollama;
        var model = selection?.Model ?? defaultModel;

        if (string.IsNullOrWhiteSpace(model))
        {
            throw new ArgumentException("A model must be selected.");
        }

        IModelClient client = provider switch
        {
            ModelProvider.Ollama => _ollamaClient,
            ModelProvider.OpenRouter => _openRouterClient,
            _ => throw new ArgumentException(
                $"Unsupported model provider: {provider}")
        };

        return (client, model);
    }
}

