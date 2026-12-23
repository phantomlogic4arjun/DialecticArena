
using DialecticArena.Infrastructure;
using DialecticArena.Models;
using System.Text.Json;

namespace DialecticArena.Evaluation;

public class DialecticEvaluator
{
    private readonly IModelClient _modelClient;

    private const string EvaluatorModel = "qwen3:8b";

    public DialecticEvaluator(IModelClient modelClient)
    {
        _modelClient = modelClient;
    }

    public async Task<EvaluationReport> EvaluateAsync(
        string topic,
        string interactionMode,
        IReadOnlyList<DebateTurn> transcript,
        CancellationToken cancellationToken = default)
    {
        var systemPrompt = """
            You are an impartial evaluator of multi-agent discussions.

            Your task is to assess the quality of reasoning and interaction,
            not to decide which participant is correct or who won.

            Follow the supplied evaluation criteria carefully.
            Base every assessment on the provided transcript.
            Return only valid JSON matching the exact requested structure.
            """;

        var userPrompt = BuildEvaluationPrompt(
            topic,
            interactionMode,
            transcript);

        var response = await _modelClient.GenerateAsync(
            EvaluatorModel,
            systemPrompt,
            userPrompt,
            cancellationToken,
            maxTokens: 2000,
            format: EvaluationJsonSchema.Schema);

        Console.WriteLine("\n--- RAW EVALUATOR RESPONSE ---");
        Console.WriteLine(response);
        Console.WriteLine("--- END RAW RESPONSE ---\n");

        var json = ExtractJson(response);

        var report = JsonSerializer.Deserialize<EvaluationReport>(
            json,
            JsonOptions);

        if (report is null)
            throw new InvalidOperationException(
                "The evaluator returned an empty report.");

        report = report with
        {
            EvaluatedAt = DateTimeOffset.UtcNow
        };

        ValidateReport(report);
        return report;
    }

    private static string ExtractJson(string response)
    {
        var cleaned = response.Trim();

        // Remove Markdown code fences if the model included them.
        if (cleaned.StartsWith("```"))
        {
            var firstNewLine = cleaned.IndexOf('\n');

            if (firstNewLine >= 0)
            {
                cleaned = cleaned[(firstNewLine + 1)..];
            }

            if (cleaned.EndsWith("```"))
            {
                cleaned = cleaned[..^3];
            }
        }

        cleaned = cleaned.Trim();

        // Extract the JSON object if the model added surrounding commentary.
        var firstBrace = cleaned.IndexOf('{');
        var lastBrace = cleaned.LastIndexOf('}');

        if (firstBrace < 0 || lastBrace < firstBrace)
        {
            throw new InvalidOperationException(
                "The evaluator did not return a valid JSON object.");
        }

        return cleaned[firstBrace..(lastBrace + 1)];
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        RespectRequiredConstructorParameters = true
    };

    internal static void ValidateReport(EvaluationReport report)
    {
        if (report.Participants.Count != 2)
        {
            throw new InvalidOperationException(
                "The evaluation must contain exactly two participants.");
        }

        var expectedParticipants = new[]
        {
            "The Analyst",
            "The Challenger"
        };

        foreach (var expected in expectedParticipants)
        {
            if (!report.Participants.Any(
                    participant => participant.Participant == expected))
            {
                throw new InvalidOperationException(
                    $"Evaluation is missing participant '{expected}'.");
            }
        }

        foreach (var participant in report.Participants)
        {
            ValidateCriteria(
                participant.Assessments,
                EvaluationCriteria.ParticipantCriteria,
                participant.Participant);
        }

        ValidateCriteria(
            report.Interaction.Assessments,
            EvaluationCriteria.InteractionCriteria,
            "interaction");
    }

    private static void ValidateCriteria(
        IEnumerable<CriterionAssessment> assessments,
        IReadOnlyList<EvaluationCriterion> expectedCriteria,
        string assessmentType)
    {
        var assessmentList = assessments.ToList();

        foreach (var expected in expectedCriteria)
        {
            var matches = assessmentList.Count(
                assessment => assessment.CriterionId == expected.Id);

            if (matches != 1)
            {
                throw new InvalidOperationException(
                    $"Expected exactly one '{expected.Id}' assessment " +
                    $"for {assessmentType}, but found {matches}.");
            }
        }

        foreach (var assessment in assessmentList)
        {
            if (assessment.Score is < 1 or > 5)
            {
                throw new InvalidOperationException(
                    $"Invalid score {assessment.Score} for criterion " +
                    $"'{assessment.CriterionId}'. Scores must be between 1 and 5.");
            }

            if (string.IsNullOrWhiteSpace(assessment.Explanation))
            {
                throw new InvalidOperationException(
                    $"Criterion '{assessment.CriterionId}' has no explanation.");
            }

            if (assessment.TranscriptEvidence is null ||
                assessment.TranscriptEvidence.Count == 0)
            {
                throw new InvalidOperationException(
                    $"Criterion '{assessment.CriterionId}' has no transcript evidence.");
            }
        }
    }

    private static string BuildEvaluationPrompt(
        string topic,
        string interactionMode,
        IReadOnlyList<DebateTurn> transcript)
    {
        var conversation = string.Join(
            "\n\n",
            transcript.Select(turn =>
                $"Turn {turn.Turn} - {turn.Agent} ({turn.Model}):\n{turn.Argument}"));

        var participantCriteria = string.Join(
            "\n",
            EvaluationCriteria.ParticipantCriteria.Select(criterion =>
                $"- {criterion.Id}: {criterion.Name}: {criterion.Description}"));

        var interactionCriteria = string.Join(
            "\n",
            EvaluationCriteria.InteractionCriteria.Select(criterion =>
                $"- {criterion.Id}: {criterion.Name}: {criterion.Description}"));

        var expectedStructure = """
            {
              "EvaluatedAt": "ISO-8601 UTC timestamp",
              "Participants": [
                {
                  "Participant": "The Analyst",
                  "Assessments": [
                    {
                      "CriterionId": "relevance",
                      "Score": 4,
                      "Explanation": "Explanation based on the transcript.",
                      "TranscriptEvidence": [
                        "Exact supporting statement from the transcript."
                      ]
                    }
                  ],
                  "Strengths": [
                    "Strength identified from the transcript."
                  ],
                  "ImprovementAreas": [
                    "Area for improvement."
                  ]
                },
                {
                  "Participant": "The Challenger",
                  "Assessments": [
                    {
                      "CriterionId": "relevance",
                      "Score": 4,
                      "Explanation": "Explanation based on the transcript.",
                      "TranscriptEvidence": [
                        "Exact supporting statement from the transcript."
                      ]
                    }
                  ],
                  "Strengths": [
                    "Strength identified from the transcript."
                  ],
                  "ImprovementAreas": [
                    "Area for improvement."
                  ]
                }
              ],
              "Interaction": {
                "Assessments": [
                  {
                    "CriterionId": "progression",
                    "Score": 4,
                    "Explanation": "Explanation based on the transcript.",
                    "TranscriptEvidence": [
                      "Supporting statement from the transcript."
                    ]
                  }
                ],
                "RepeatedPatterns": [],
                "UnsupportedClaims": [],
                "Summary": "A concise summary of the interaction."
              }
            }
            """;

        return $"""
            Evaluate the following multi-agent interaction.

            TOPIC:
            {topic}

            INTERACTION MODE:
            {interactionMode}

            PARTICIPANT EVALUATION CRITERIA:
            {participantCriteria}

            INTERACTION EVALUATION CRITERIA:
            {interactionCriteria}

            SCORING GUIDANCE:
            {EvaluationCriteria.ScoringGuidance}

            COMPLETE TRANSCRIPT:
            {conversation}

            Evaluate each participant separately and evaluate the interaction as a whole.

            For every participant:
            - Include all six participant criteria.
            - Assign an integer score from 1 to 5 for each criterion.
            - Explain each score.
            - Provide specific supporting evidence from the transcript.
            - Identify strengths and improvement areas.

            For the interaction:
            - Include all three interaction criteria.
            - Assign an integer score from 1 to 5 for each criterion.
            - Explain each score and provide transcript evidence.
            - Identify repeated or circular discussion patterns.
            - Identify claims that require external verification.
            - Provide a concise overall summary.

            Be fair to both participants.
            Do not declare a winner.
            Do not invent transcript evidence.
            Do not treat claims made by participants as verified facts.

            EXPECTED JSON STRUCTURE:
            {expectedStructure}

            STRICT OUTPUT REQUIREMENTS:
            - Follow the JSON structure exactly.
            - Use the exact property names shown.
            - Participants must be an array, not separate participant objects.
            - Assessments must be arrays of CriterionAssessment objects.
            - Use the exact CriterionId values supplied in the criteria.
            - Include every criterion exactly once.
            - Include both participants with their exact names.
            - Include all required properties.
            - EvaluatedAt must be a valid ISO-8601 UTC timestamp.
            - Return valid JSON only.
            - Do not add Markdown formatting or commentary.
            """;
    }
}
