namespace DialecticArena.Models;

public enum ModelProvider
{
    Ollama,
    OpenRouter
}

public record ModelSelection(
    ModelProvider Provider,
    string Model
);