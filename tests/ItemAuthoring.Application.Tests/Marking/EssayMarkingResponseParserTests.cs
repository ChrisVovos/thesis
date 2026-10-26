using ItemAuthoring.Application.Common;
using ItemAuthoring.Application.Marking;
using ItemAuthoring.Application.Marking.Dtos;
using ItemAuthoring.Infrastructure.Marking;
using Shouldly;

namespace ItemAuthoring.Application.Tests.Marking;

public sealed class EssayMarkingResponseParserTests
{
    private static readonly string ExpectedOutput = ThesisDocuments.FencedBlockAfter(
        ThesisDocuments.ReadPromptDocument(),
        "### Expected output",
        "json");

    [Fact]
    public void The_documented_expected_output_is_read_into_the_proposal_shape()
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
    public void The_documented_expected_output_satisfies_the_marking_contract()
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
