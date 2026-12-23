
using DialecticArena.Evaluation;

namespace DialecticArena.Tests.Evaluation;

public class DialecticEvaluatorTests
{
    [Fact]
    public void ValidateReport_AcceptsCompleteValidReport()
    {
        var report = CreateValidReport();

        DialecticEvaluator.ValidateReport(report);
    }

    [Fact]
    public void ValidateReport_RejectsInvalidScore()
    {
        var report = CreateValidReport();
        var participant = report.Participants[0];

        var invalidAssessments = participant.Assessments
            .Select(a => a with
            {
                Score = a.CriterionId == "relevance" ? 6 : a.Score
            })
            .ToList();

        var updatedParticipant = participant with
        {
            Assessments = invalidAssessments
        };

        var invalidReport = report with
        {
            Participants =
            [
                updatedParticipant,
                report.Participants[1]
            ]
        };

        Assert.Throws<InvalidOperationException>(
            () => DialecticEvaluator.ValidateReport(invalidReport));
    }

    [Fact]
    public void ValidateReport_RejectsMissingParticipantCriterion()
    {
        var report = CreateValidReport();
        var participant = report.Participants[0];

        var updatedParticipant = participant with
        {
            Assessments = participant.Assessments
                .Where(a => a.CriterionId != "relevance")
                .ToList()
        };

        var invalidReport = report with
        {
            Participants =
            [
                updatedParticipant,
                report.Participants[1]
            ]
        };

        Assert.Throws<InvalidOperationException>(
            () => DialecticEvaluator.ValidateReport(invalidReport));
    }

    private static EvaluationReport CreateValidReport()
    {
        var participants = new[]
        {
            CreateParticipant("The Analyst"),
            CreateParticipant("The Challenger")
        };

        var interactionAssessments =
            EvaluationCriteria.InteractionCriteria
                .Select(CreateAssessment)
                .ToList();

        var interaction = new InteractionEvaluation(
            interactionAssessments,
            ["Some repeated discussion"],
            ["One claim needs verification"],
            "A productive discussion.");

        return new EvaluationReport(
            DateTimeOffset.UtcNow,
            participants,
            interaction);
    }

    private static ParticipantEvaluation CreateParticipant(
        string name)
    {
        var assessments = EvaluationCriteria.ParticipantCriteria
            .Select(CreateAssessment)
            .ToList();

        return new ParticipantEvaluation(
            name,
            assessments,
            ["Clear reasoning"],
            ["Could explore counterarguments further"]);
    }

    private static CriterionAssessment CreateAssessment(
        EvaluationCriterion criterion)
    {
        return new CriterionAssessment(
            criterion.Id,
            4,
            "Demonstrated this quality during the discussion.",
            ["Example from the transcript"]);
    }
}
