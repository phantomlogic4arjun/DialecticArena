using DialecticArena.Evaluation;
using DialecticArena.Tests.Evaluation;
using Microsoft.Extensions.AI.Evaluation;

namespace DialecticArena.Tests;

public class EvaluationMetricAdapterTests
{
    [Fact]
    public void ConvertsCriterionAssessmentToNumericMetric()
    {
        var assessment = new CriterionAssessment(
            "reasoning_depth",
            4,
            "Examined assumptions and considered counterarguments.",
            ["The participant challenged the initial assumption."]);

        var result = EvaluationMetricAdapter.ToEvaluationResult(assessment);

        var metric = result.Get<NumericMetric>("reasoning_depth");

        Assert.Equal(4, metric.Value);
    }

    [Fact]
    public void RejectsScoresOutsideValidRange()
    {
        var assessment = new CriterionAssessment(
            "reasoning_depth",
            6,
            "Invalid score.",
            []);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => EvaluationMetricAdapter.ToEvaluationResult(assessment));
    }
}