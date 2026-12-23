
using DialecticArena.Interaction;

namespace DialecticArena.Models;

public record DebateRequest(
    string Topic,
    InteractionMode Mode = InteractionMode.Adversarial,
    int? ResponsesPerAgent = 3,
    int? MaxTurns = 20
);

public record OllamaResponse(OllamaMessage? Message);

public record OllamaMessage(string? Content);

public record DebateTurn(
    int Turn,
    string Agent,
    string Model,
    string Argument
);

public record EvaluationRequest(
    string Topic,
    InteractionMode Mode,
    List<DebateTurn> Turns
);
