
namespace DialecticArena.Evaluation;

// Defines what we want to evaluate.
public record EvaluationCriterion(
    string Id,
    string Name,
    string Description
);

// Our initial evaluation rubric.
public static class EvaluationCriteria
{
    public static IReadOnlyList<EvaluationCriterion> ParticipantCriteria { get; } =
    [
        new("relevance", "Relevance",
            "Does the participant address the topic and respond to the discussion?"),
        new("reasoning_depth", "Reasoning depth",
            "Does the participant examine assumptions, implications and counterarguments?"),
        new("engagement", "Engagement",
            "Does the participant meaningfully engage with the other participant's ideas?"),
        new("originality", "Originality",
            "Does the participant introduce useful new perspectives, examples or questions?"),
        new("intellectual_flexibility", "Intellectual flexibility",
            "Can the participant acknowledge valid arguments or revise an earlier position?"),
        new("factual_grounding", "Factual grounding",
            "Does the participant distinguish supported claims from interpretation and speculation?")
    ];

    public static IReadOnlyList<EvaluationCriterion> InteractionCriteria { get; } =
    [
        new("progression", "Conversation progression",
            "Does the conversation develop and explore new ideas rather than remain static?"),
        new("repetition", "Repetition",
            "Does the conversation repeatedly revisit arguments without adding substance?"),
        new("balance", "Participation balance",
            "Do both participants contribute meaningfully to the interaction?")
    ];

    public const string ScoringGuidance =
        "Score each criterion from 1 to 5. " +
        "1 = Poor, 2 = Weak, 3 = Adequate, 4 = Strong, 5 = Excellent. " +
        "Scores must be supported by examples from the transcript. " +
        "Do not invent evidence or treat unsupported claims as verified facts.";
}
