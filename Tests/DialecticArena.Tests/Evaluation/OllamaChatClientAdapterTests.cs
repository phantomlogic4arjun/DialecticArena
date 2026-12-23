
using DialecticArena.Evaluation;
using DialecticArena.Infrastructure;
using Microsoft.Extensions.AI;
using System.Text.Json;

namespace DialecticArena.Tests.Evaluation;

public class OllamaChatClientAdapterTests
{
    [Fact]
    public async Task SendsMessagesToConfiguredModel()
    {
        var fakeClient = new FakeModelClient();

        using var adapter = new OllamaChatClientAdapter(
            fakeClient,
            "qwen3:8b");

        var messages = new[]
        {
            new ChatMessage(ChatRole.System, "You are an evaluator."),
            new ChatMessage(ChatRole.User, "Evaluate this interaction.")
        };

        var response = await adapter.GetResponseAsync(messages);

        Assert.Equal("qwen3:8b", fakeClient.LastModel);
        Assert.Equal("You are an evaluator.", fakeClient.LastSystemPrompt);
        Assert.Equal("Evaluate this interaction.", fakeClient.LastUserPrompt);
        Assert.Equal("Fake response", response.Text);
    }

    private class FakeModelClient : IModelClient
    {
        public string? LastModel { get; private set; }
        public string? LastSystemPrompt { get; private set; }
        public string? LastUserPrompt { get; private set; }

        public Task<string> GenerateAsync(
            string model,
            string systemPrompt,
            string userPrompt,
            CancellationToken cancellationToken = default,
            int maxTokens = 150,
            JsonElement? format = null)
        {
            LastModel = model;
            LastSystemPrompt = systemPrompt;
            LastUserPrompt = userPrompt;

            return Task.FromResult("Fake response");
        }

        public async Task StreamAsync(
            string model,
            string systemPrompt,
            string userPrompt,
            Func<string, Task> onToken,
            CancellationToken cancellationToken = default,
            int maxTokens = 150)
        {
            LastModel = model;
            LastSystemPrompt = systemPrompt;
            LastUserPrompt = userPrompt;

            await onToken("Fake response");
        }
    }
}

