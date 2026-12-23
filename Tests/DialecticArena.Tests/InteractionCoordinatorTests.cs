
using DialecticArena.Infrastructure;
using DialecticArena.Interaction;
using DialecticArena.Models;
using System.Text.Json;

namespace DialecticArena.Tests;

public class InteractionCoordinatorTests
{
    [Fact]
    public async Task FirstTurn_SelectsAnalyst()
    {
        var fakeOllama = new FakeModelClient();
        var fakeOpenRouter = new FakeModelClient();
        var coordinator = CreateCoordinator(fakeOllama, fakeOpenRouter);

        var result = await coordinator.GenerateTurnAsync(
            "Does free will exist?",
            1,
            6,
            Array.Empty<DebateTurn>(),
            InteractionMode.Adversarial);

        Assert.Equal("The Analyst", result.Agent);
        Assert.Equal("qwen3:8b", result.Model);
        Assert.Equal("Fake response", result.Argument);
        Assert.Equal("qwen3:8b", fakeOllama.LastModel);
    }

    [Fact]
    public async Task SecondTurn_SelectsChallenger()
    {
        var fakeOllama = new FakeModelClient();
        var fakeOpenRouter = new FakeModelClient();
        var coordinator = CreateCoordinator(fakeOllama, fakeOpenRouter);

        var result = await coordinator.GenerateTurnAsync(
            "Does free will exist?",
            2,
            6,
            Array.Empty<DebateTurn>(),
            InteractionMode.Adversarial);

        Assert.Equal("The Challenger", result.Agent);
        Assert.Equal("gemma3:4b", result.Model);
        Assert.Equal("gemma3:4b", fakeOllama.LastModel);
    }

    [Fact]
    public async Task AdversarialMode_IncludesAdversarialInstructions()
    {
        var fakeOllama = new FakeModelClient();
        var fakeOpenRouter = new FakeModelClient();
        var coordinator = CreateCoordinator(fakeOllama, fakeOpenRouter);

        await coordinator.GenerateTurnAsync(
            "Does free will exist?",
            2,
            6,
            Array.Empty<DebateTurn>(),
            InteractionMode.Adversarial);

        Assert.Contains(
            "INTERACTION MODE: ADVERSARIAL",
            fakeOllama.LastSystemPrompt);

        Assert.Contains(
            "rigorous intellectual disagreement",
            fakeOllama.LastSystemPrompt);
    }

    [Fact]
    public async Task EmergentMode_IncludesEmergentInstructions()
    {
        var fakeOllama = new FakeModelClient();
        var fakeOpenRouter = new FakeModelClient();
        var coordinator = CreateCoordinator(fakeOllama, fakeOpenRouter);

        await coordinator.GenerateTurnAsync(
            "Does free will exist?",
            2,
            6,
            Array.Empty<DebateTurn>(),
            InteractionMode.Emergent);

        Assert.Contains(
            "INTERACTION MODE: EMERGENT",
            fakeOllama.LastSystemPrompt);

        Assert.Contains(
            "not required to debate, agree, disagree",
            fakeOllama.LastSystemPrompt);
    }

    [Fact]
    public async Task GenerateTurn_IncludesPreviousDiscussionInPrompt()
    {
        var fakeOllama = new FakeModelClient();
        var fakeOpenRouter = new FakeModelClient();
        var coordinator = CreateCoordinator(fakeOllama, fakeOpenRouter);

        var transcript = new List<DebateTurn>
        {
            new(
                1,
                "The Analyst",
                "qwen3:8b",
                "Free will may be an illusion created by our perception of choice.")
        };

        await coordinator.GenerateTurnAsync(
            "Does free will exist?",
            2,
            6,
            transcript,
            InteractionMode.Emergent);

        Assert.Contains(
            "Free will may be an illusion",
            fakeOllama.LastUserPrompt);

        Assert.Contains(
            "The Analyst",
            fakeOllama.LastUserPrompt);
    }

    [Fact]
    public async Task AnalystSelection_UsesOpenRouterClient()
    {
        var fakeOllama = new FakeModelClient();
        var fakeOpenRouter = new FakeModelClient();
        var coordinator = CreateCoordinator(fakeOllama, fakeOpenRouter);

        var selection = new ModelSelection(
            ModelProvider.OpenRouter,
            "openai/gpt-4.1");

        var result = await coordinator.GenerateTurnAsync(
            "Does free will exist?",
            1,
            6,
            Array.Empty<DebateTurn>(),
            InteractionMode.Adversarial,
            analystModel: selection);

        Assert.Equal("openai/gpt-4.1", result.Model);
        Assert.Equal("openai/gpt-4.1", fakeOpenRouter.LastModel);
        Assert.Null(fakeOllama.LastModel);
    }

    [Fact]
    public async Task ChallengerSelection_UsesOpenRouterIndependently()
    {
        var fakeOllama = new FakeModelClient();
        var fakeOpenRouter = new FakeModelClient();
        var coordinator = CreateCoordinator(fakeOllama, fakeOpenRouter);

        var selection = new ModelSelection(
            ModelProvider.OpenRouter,
            "anthropic/claude-sonnet-4");

        var result = await coordinator.GenerateTurnAsync(
            "Does free will exist?",
            2,
            6,
            Array.Empty<DebateTurn>(),
            InteractionMode.Adversarial,
            challengerModel: selection);

        Assert.Equal("anthropic/claude-sonnet-4", result.Model);
        Assert.Equal("anthropic/claude-sonnet-4", fakeOpenRouter.LastModel);
        Assert.Null(fakeOllama.LastModel);
    }

    private static InteractionCoordinator CreateCoordinator(
        FakeModelClient fakeOllama,
        FakeModelClient fakeOpenRouter)
    {
        var resolver = new ModelClientResolver(
            fakeOllama,
            fakeOpenRouter);

        return new InteractionCoordinator(resolver);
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

