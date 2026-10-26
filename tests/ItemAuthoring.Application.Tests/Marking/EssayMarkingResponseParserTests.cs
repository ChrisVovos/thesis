using ItemAuthoring.Application.Common;
using ItemAuthoring.Application.Marking;
using ItemAuthoring.Application.Marking.Dtos;
using ItemAuthoring.Infrastructure.Marking;
using Shouldly;

namespace ItemAuthoring.Application.Tests.Marking;

public sealed class EssayMarkingResponseParserTests
{
    /// <summary>The output the worked example is expected to produce: 1.5 + 1.5 + 0.5 out of 5.</summary>
    private const string ExpectedOutput = """
        {
          "awarded_score": 3.5,
          "maximum_score": 5,
          "word_count": 71,
          "within_expected_length": false,
          "criteria": [
            {
              "criterion": "Sets up the assumption that the root equals a fraction in lowest terms.",
              "points_available": 1.5,
              "points_awarded": 1.5,
              "met": "fully",
              "evidence": "\"Suppose the square root of two equals p/q, where p and q are whole numbers with no common factor.\""
            },
            {
              "criterion": "Derives that both the numerator and the denominator must be even.",
              "points_available": 2.5,
              "points_awarded": 1.5,
              "met": "partially",
              "evidence": "p even is derived correctly from p² being even. q even is only asserted (\"Then q must also be even\"); the step of writing p as 2k and simplifying to q² = 2k² is missing."
            },
            {
              "criterion": "Names the contradiction with the lowest-terms assumption.",
              "points_available": 1,
              "points_awarded": 0.5,
              "met": "partially",
              "evidence": "\"both p and q are even, which is impossible\" states a contradiction but does not say what it contradicts, namely that p and q have no common factor."
            }
          ],
          "feedback_for_candidate": "You set up the proof correctly and showed why p must be even. To complete the argument, show why q is even as well: write p as 2k, substitute, and simplify to q² = 2k². Finish by stating explicitly that both being even contradicts your assumption that p and q share no common factor.",
          "rationale_for_examiner": "The guidance names three points; I weighted them 1.5 / 2.5 / 1 because the evenness derivation is the bulk of the proof. Full credit for the set-up. Partial credit for the derivation: p even is shown, q even is asserted without the substitution. Partial credit for the contradiction: it is named but not tied to the lowest-terms assumption. The response is below the expected length (71 words against a minimum of 120); per the length policy this is reported, not penalised.",
          "confidence": "high",
          "needs_human_review": false,
          "review_reasons": [],
          "flags": ["too_short"]
        }
        """;

    [Fact]
    public void The_worked_example_output_is_read_into_the_proposal_shape()
    {
        var result = EssayMarkingResponseParser.Parse(ExpectedOutput);

        result.IsSuccess.ShouldBeTrue(result.Error.Message);
        var proposal = result.Value;
        proposal.AwardedScore.ShouldBe(3.5m);
        proposal.MaximumScore.ShouldBe(5m);
        proposal.WordCount.ShouldBe(71);
        proposal.WithinExpectedLength.ShouldBeFalse();
        proposal.Criteria.Count.ShouldBe(3);
        proposal.Criteria[0].Met.ShouldBe(CriterionAttainment.Fully);
        proposal.Criteria[1].Met.ShouldBe(CriterionAttainment.Partially);
        proposal.Criteria[1].PointsAvailable.ShouldBe(2.5m);
        proposal.Criteria[1].PointsAwarded.ShouldBe(1.5m);
        proposal.Criteria[2].Evidence.ShouldContain("does not say what it contradicts");
        proposal.Confidence.ShouldBe(MarkingConfidence.High);
        proposal.NeedsHumanReview.ShouldBeFalse();
        proposal.ReviewReasons.ShouldBeEmpty();
        proposal.Flags.ShouldBe([MarkingFlag.TooShort]);
        proposal.FeedbackForCandidate.ShouldStartWith("You set up the proof correctly");
        proposal.RationaleForExaminer.ShouldContain("1.5 / 2.5 / 1");
    }

    [Fact]
    public void The_worked_example_output_satisfies_the_marking_contract()
    {
        var proposal = EssayMarkingResponseParser.Parse(ExpectedOutput).Value;

        EssayMarkingInvariants.Validate(proposal, 5m).IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public void Text_that_is_not_json_is_a_failed_marking()
    {
        var result = EssayMarkingResponseParser.Parse("I would award 3.5 points.");

        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe(EssayMarkingInvariants.ErrorCode);
        result.Error.Type.ShouldBe(ErrorType.Unavailable);
    }

    [Fact]
    public void An_unknown_attainment_level_is_a_failed_marking_rather_than_a_default()
    {
        var json = ExpectedOutput.Replace("\"partially\"", "\"mostly\"", StringComparison.Ordinal);

        var result = EssayMarkingResponseParser.Parse(json);

        result.IsFailure.ShouldBeTrue();
        result.Error.Message.ShouldContain("'mostly'");
    }

    [Fact]
    public void An_unknown_flag_is_a_failed_marking()
    {
        var json = ExpectedOutput.Replace("\"too_short\"", "\"suspicious\"", StringComparison.Ordinal);

        var result = EssayMarkingResponseParser.Parse(json);

        result.IsFailure.ShouldBeTrue();
        result.Error.Message.ShouldContain("'suspicious'");
    }

    [Fact]
    public void A_missing_required_field_is_a_failed_marking()
    {
        var result = EssayMarkingResponseParser.Parse("""{ "awarded_score": 1, "maximum_score": 5 }""");

        result.IsFailure.ShouldBeTrue();
        result.Error.Message.ShouldContain("required field");
    }

    [Fact]
    public void A_number_written_as_a_string_is_rejected()
    {
        var json = ExpectedOutput.Replace("\"awarded_score\": 3.5", "\"awarded_score\": \"3.5\"", StringComparison.Ordinal);

        EssayMarkingResponseParser.Parse(json).IsFailure.ShouldBeTrue();
    }
}
