using ItemAuthoring.Application.Common;
using ItemAuthoring.Application.Marking;
using ItemAuthoring.Application.Marking.Dtos;
using Shouldly;

namespace ItemAuthoring.Application.Tests.Marking;

public sealed class EssayMarkingInvariantsTests
{
    private const decimal Maximum = 5m;

    /// <summary>The worked example of the document: 1.5 + 1.5 + 0.5 out of 1.5 + 2.5 + 1.</summary>
    internal static EssayMarkingDto ValidProposal() => new()
    {
        AwardedScore = 3.5m,
        MaximumScore = Maximum,
        WordCount = 71,
        WithinExpectedLength = false,
        Criteria =
        [
            Criterion(1.5m, 1.5m, CriterionAttainment.Fully),
            Criterion(2.5m, 1.5m, CriterionAttainment.Partially),
            Criterion(1m, 0.5m, CriterionAttainment.Partially),
        ],
        FeedbackForCandidate = "Show why q is even as well.",
        RationaleForExaminer = "Weighted 1.5 / 2.5 / 1.",
        Confidence = MarkingConfidence.High,
        Flags = [MarkingFlag.TooShort],
    };

    [Fact]
    public void A_proposal_that_adds_up_passes()
    {
        EssayMarkingInvariants.Validate(ValidProposal(), Maximum).IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public void A_violation_is_reported_as_an_unavailable_marking_with_the_stable_code()
    {
        var result = EssayMarkingInvariants.Validate(ValidProposal() with { MaximumScore = 10m }, Maximum);

        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe(EssayMarkingInvariants.ErrorCode);
        result.Error.Type.ShouldBe(ErrorType.Unavailable);
        result.Error.Message.ShouldContain("echoed as 10 instead of 5");
    }

    [Fact]
    public void The_awarded_score_may_not_exceed_the_maximum()
    {
        var proposal = ValidProposal() with
        {
            AwardedScore = 6m,
            Criteria = [Criterion(5m, 6m, CriterionAttainment.Fully)],
        };

        EssayMarkingInvariants.Validate(proposal, Maximum).Error.Message.ShouldContain("outside 0 to 5");
    }

    [Fact]
    public void The_awarded_score_must_equal_the_sum_of_the_criterion_points()
    {
        var proposal = ValidProposal() with { AwardedScore = 4m };

        EssayMarkingInvariants.Validate(proposal, Maximum).Error.Message.ShouldContain("add up to 3.5");
    }

    [Fact]
    public void The_available_points_must_equal_the_maximum_score()
    {
        var proposal = ValidProposal() with
        {
            Criteria =
            [
                Criterion(2m, 1.5m, CriterionAttainment.Partially),
                Criterion(2m, 1.5m, CriterionAttainment.Partially),
                Criterion(2m, 0.5m, CriterionAttainment.Partially),
            ],
        };

        EssayMarkingInvariants.Validate(proposal, Maximum).Error.Message.ShouldContain("add up to 6");
    }

    [Fact]
    public void A_criterion_may_not_award_more_than_it_carries()
    {
        var proposal = ValidProposal() with
        {
            AwardedScore = 4.5m,
            Criteria =
            [
                Criterion(1.5m, 2.5m, CriterionAttainment.Fully),
                Criterion(2.5m, 1.5m, CriterionAttainment.Partially),
                Criterion(1m, 0.5m, CriterionAttainment.Partially),
            ],
        };

        EssayMarkingInvariants.Validate(proposal, Maximum).Error.Message.ShouldContain("criterion 1 awards 2.5 of 1.5");
    }

    [Fact]
    public void Points_are_limited_to_two_decimal_places()
    {
        var proposal = ValidProposal() with
        {
            AwardedScore = 3.505m,
            Criteria =
            [
                Criterion(1.5m, 1.505m, CriterionAttainment.Fully),
                Criterion(2.5m, 1.5m, CriterionAttainment.Partially),
                Criterion(1m, 0.5m, CriterionAttainment.Partially),
            ],
        };

        EssayMarkingInvariants.Validate(proposal, Maximum).Error.Message.ShouldContain("two decimal places");
    }

    [Fact]
    public void A_sum_within_a_hundredth_is_accepted()
    {
        var proposal = ValidProposal() with
        {
            AwardedScore = 3.5m,
            Criteria =
            [
                Criterion(1.5m, 1.5m, CriterionAttainment.Fully),
                Criterion(2.5m, 1.5m, CriterionAttainment.Partially),
                Criterion(1m, 0.49m, CriterionAttainment.Partially),
            ],
        };

        EssayMarkingInvariants.Validate(proposal, Maximum).IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public void A_blank_response_may_have_no_criteria_and_scores_zero()
    {
        var proposal = ValidProposal() with
        {
            AwardedScore = 0m,
            Criteria = [],
            Flags = [MarkingFlag.Blank],
        };

        EssayMarkingInvariants.Validate(proposal, Maximum).IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public void A_response_without_criteria_must_be_flagged_blank_or_off_topic()
    {
        var proposal = ValidProposal() with { AwardedScore = 0m, Criteria = [], Flags = [] };

        EssayMarkingInvariants.Validate(proposal, Maximum).Error.Message.ShouldContain("not flagged as blank or off topic");
    }

    [Fact]
    public void A_response_without_criteria_cannot_score()
    {
        var proposal = ValidProposal() with
        {
            AwardedScore = 2m,
            Criteria = [],
            Flags = [MarkingFlag.OffTopic],
        };

        EssayMarkingInvariants.Validate(proposal, Maximum).Error.Message.ShouldContain("must score 0");
    }

    private static EssayCriterionMarkDto Criterion(decimal available, decimal awarded, CriterionAttainment met) => new()
    {
        Criterion = "A criterion.",
        PointsAvailable = available,
        PointsAwarded = awarded,
        Met = met,
        Evidence = "Evidence.",
    };
}
