

namespace DialecticArena.Evaluation;

// An individual score, with an explanation and supporting
// examples from the conversation.
public record CriterionAssessment(
    string CriterionId,
    int Score,
    string Explanation,
    IReadOnlyList<string> TranscriptEvidence
);

// Evaluation of one participant.
public record ParticipantEvaluation(
    string Participant,
    IReadOnlyList<CriterionAssessment> Assessments,
    IReadOnlyList<string> Strengths,
    IReadOnlyList<string> ImprovementAreas
);

// Evaluation of the conversation as a whole.
public record InteractionEvaluation(
    IReadOnlyList<CriterionAssessment> Assessments,
    IReadOnlyList<string> RepeatedPatterns,
    IReadOnlyList<string> UnsupportedClaims,
    string Summary
);

// Complete evaluation report.
public record EvaluationReport(
    DateTimeOffset EvaluatedAt,
    IReadOnlyList<ParticipantEvaluation> Participants,
    InteractionEvaluation Interaction
);

