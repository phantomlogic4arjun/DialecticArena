
using DialecticArena.Evaluation;
using Microsoft.Extensions.AI.Evaluation;

namespace DialecticArena.Tests.Evaluation;

public static class EvaluationMetricAdapter
{
    public static EvaluationResult ToEvaluationResult(
        CriterionAssessment assessment)
    {
        if (assessment.Score is < 1 or > 5)
        {
            throw new ArgumentOutOfRangeException(
                nameof(assessment),
                "Evaluation scores must be between 1 and 5.");
        }

        var metric = new NumericMetric(
            assessment.CriterionId,
            (double)assessment.Score,
            assessment.Explanation);

        return new EvaluationResult([metric]);
    }
}
