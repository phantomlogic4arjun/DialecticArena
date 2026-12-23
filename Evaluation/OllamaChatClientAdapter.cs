
using DialecticArena.Infrastructure;
using Microsoft.Extensions.AI;

namespace DialecticArena.Evaluation;

public class OllamaChatClientAdapter : IChatClient
{
    private readonly IModelClient _modelClient;
    private readonly string _model;

    public OllamaChatClientAdapter(
        IModelClient modelClient,
        string model)
    {
        _modelClient = modelClient;
        _model = model;
    }

    public async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var messageList = messages.ToList();

        var systemPrompt = string.Join(
            "\n",
            messageList
                .Where(m => m.Role == ChatRole.System)
                .Select(m => m.Text));

        var userPrompt = string.Join(
            "\n",
            messageList
                .Where(m => m.Role != ChatRole.System)
                .Select(m => m.Text));

        var response = await _modelClient.GenerateAsync(
            _model,
            systemPrompt,
            userPrompt,
            cancellationToken);

        return new ChatResponse(
            new ChatMessage(ChatRole.Assistant, response));
    }

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        [System.Runtime.CompilerServices.EnumeratorCancellation]
        CancellationToken cancellationToken = default)
    {
        var response = await GetResponseAsync(
            messages,
            options,
            cancellationToken);

        yield return new ChatResponseUpdate(
            ChatRole.Assistant,
            response.Text);
    }

    public object? GetService(
        Type serviceType,
        object? serviceKey = null)
    {
        return serviceType.IsInstanceOfType(this)
            ? this
            : null;
    }

    public void Dispose()
    {
    }
}
