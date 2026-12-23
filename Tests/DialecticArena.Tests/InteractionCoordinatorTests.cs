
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
        // Arrange
        var fakeClient = new FakeModelClient();
        var coordinator = new InteractionCoordinator(fakeClient);

        // Act
        var result = await coordinator.GenerateTurnAsync(
            "Does free will exist?",
            1,
            6,
            Array.Empty<DebateTurn>(),
            InteractionMode.Adversarial);

        // Assert
        Assert.Equal("The Analyst", result.Agent);
        Assert.Equal("qwen3:8b", result.Model);
        Assert.Equal("Fake response", result.Argument);
        Assert.Equal("qwen3:8b", fakeClient.LastModel);
    }

    [Fact]
    public async Task SecondTurn_SelectsChallenger()
    {
        // Arrange
        var fakeClient = new FakeModelClient();
        var coordinator = new InteractionCoordinator(fakeClient);

        // Act
        var result = await coordinator.GenerateTurnAsync(
            "Does free will exist?",
            2,
            6,
            Array.Empty<DebateTurn>(),
            InteractionMode.Adversarial);

        // Assert
        Assert.Equal("The Challenger", result.Agent);
        Assert.Equal("gemma3:4b", result.Model);
        Assert.Equal("gemma3:4b", fakeClient.LastModel);
    }

    [Fact]
    public async Task AdversarialMode_IncludesAdversarialInstructions()
    {
        var fakeClient = new FakeModelClient();
        var coordinator = new InteractionCoordinator(fakeClient);

        await coordinator.GenerateTurnAsync(
            "Does free will exist?",
            2,
            6,
            Array.Empty<DebateTurn>(),
            InteractionMode.Adversarial);

        Assert.Contains("INTERACTION MODE: ADVERSARIAL", fakeClient.LastSystemPrompt);
        Assert.Contains("rigorous intellectual disagreement", fakeClient.LastSystemPrompt);
    }

    [Fact]
    public async Task EmergentMode_IncludesEmergentInstructions()
    {
        var fakeClient = new FakeModelClient();
        var coordinator = new InteractionCoordinator(fakeClient);

        await coordinator.GenerateTurnAsync(
            "Does free will exist?",
            2,
            6,
            Array.Empty<DebateTurn>(),
            InteractionMode.Emergent);

        Assert.Contains("INTERACTION MODE: EMERGENT", fakeClient.LastSystemPrompt);
        Assert.Contains("not required to debate, agree, disagree", fakeClient.LastSystemPrompt);
    }

    [Fact]
    public async Task GenerateTurn_IncludesPreviousDiscussionInPrompt()
    {
        var fakeClient = new FakeModelClient();
        var coordinator = new InteractionCoordinator(fakeClient);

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
            fakeClient.LastUserPrompt);

        Assert.Contains(
            "The Analyst",
            fakeClient.LastUserPrompt);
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
    }
}
