using ItemAuthoring.Application.Abstractions.Marking;
using ItemAuthoring.Application.Abstractions.Persistence;
using ItemAuthoring.Application.Common;
using ItemAuthoring.Application.Exams.Dtos;
using ItemAuthoring.Application.Items.Dtos;
using ItemAuthoring.Application.Marking;
using ItemAuthoring.Application.Marking.Commands;
using ItemAuthoring.Application.Marking.Dtos;
using ItemAuthoring.Domain.Items;
using NSubstitute;
using Shouldly;

namespace ItemAuthoring.Application.Tests.Marking;

public sealed class MarkEssayResponseCommandHandlerTests
{
    private static readonly Guid ExamId = Guid.CreateVersion7();
    private static readonly Guid ExamItemId = Guid.CreateVersion7();
    private static readonly Guid ItemId = Guid.CreateVersion7();

    private readonly IExamReadStore _exams = Substitute.For<IExamReadStore>();
    private readonly IItemReadStore _items = Substitute.For<IItemReadStore>();
    private readonly IEssayMarker _marker = Substitute.For<IEssayMarker>();

    private MarkEssayResponseCommandHandler Handler() => new(_exams, _items, _marker);

    private static MarkEssayResponseCommand Command(string response = "Suppose the root equals p/q.")
        => new(ExamId, ExamItemId, response);

    /// <summary>An exam with one placement of the item, worth 4 points through an override.</summary>
    private void ExamWithPlacement(decimal effectiveScore = 4m)
    {
        _exams.GetDetailAsync(ExamId, Arg.Any<CancellationToken>()).Returns(new ExamDetailDto
        {
            Summary = new ExamSummaryDto { Id = ExamId, Title = "Midterm" },
            Sections =
            [
                new ExamSectionDto
                {
                    Id = Guid.CreateVersion7(),
                    Title = "Part A",
                    Items =
                    [
                        new ExamItemDto
                        {
                            Id = ExamItemId,
                            ItemId = ItemId,
                            ScoreOverride = effectiveScore,
                            EffectiveScore = effectiveScore,
                        },
                    ],
                },
            ],
        });
    }

    private void EssayItem(string? rubricGuidance = "Award marks for the set-up, the derivation and the contradiction.")
    {
        _items.GetDetailAsync(ItemId, Arg.Any<CancellationToken>()).Returns(new ItemDetailDto
        {
            Summary = new ItemSummaryDto
            {
                Id = ItemId,
                Type = ItemType.Essay,
                Stem = "Explain why the square root of two is irrational.",
                Difficulty = DifficultyLevel.Hard,
                CategoryName = "Foundations",
                MaximumScore = 5m,
            },
            RubricGuidance = rubricGuidance,
            RubricMinimumWords = 120,
            RubricMaximumWords = 350,
            SampleAnswer = "Assume the root equals p/q in lowest terms.",
        });
    }

    private static EssayMarkingDto Proposal(decimal maximumScore) => new()
    {
        AwardedScore = 3m,
        MaximumScore = maximumScore,
        WordCount = 80,
        WithinExpectedLength = false,
        Criteria =
        [
            new EssayCriterionMarkDto { Criterion = "Set-up.", PointsAvailable = 1m, PointsAwarded = 1m, Met = CriterionAttainment.Fully, Evidence = "Quoted." },
            new EssayCriterionMarkDto { Criterion = "Derivation.", PointsAvailable = 2m, PointsAwarded = 1.5m, Met = CriterionAttainment.Partially, Evidence = "Quoted." },
            new EssayCriterionMarkDto { Criterion = "Contradiction.", PointsAvailable = 1m, PointsAwarded = 0.5m, Met = CriterionAttainment.Partially, Evidence = "Quoted." },
        ],
        FeedbackForCandidate = "Show why q is even.",
        RationaleForExaminer = "Weighted 1 / 2 / 1.",
        Confidence = MarkingConfidence.High,
        Flags = [MarkingFlag.TooShort],
    };

    [Fact]
    public async Task A_missing_exam_is_reported_as_not_found()
    {
        _exams.GetDetailAsync(ExamId, Arg.Any<CancellationToken>()).Returns((ExamDetailDto?)null);

        var result = await Handler().HandleAsync(Command(), default);

        result.Error.Code.ShouldBe("exam.not_found");
        result.Error.Type.ShouldBe(ErrorType.NotFound);
        await _marker.DidNotReceiveWithAnyArgs().MarkAsync(default!, default);
    }

    [Fact]
    public async Task A_placement_the_exam_does_not_contain_is_reported_as_not_found()
    {
        ExamWithPlacement();

        var result = await Handler().HandleAsync(
            Command() with { ExamItemId = Guid.CreateVersion7() },
            default);

        result.Error.Code.ShouldBe("exam.item_not_found");
        result.Error.Type.ShouldBe(ErrorType.NotFound);
    }

    [Fact]
    public async Task A_placement_whose_item_no_longer_exists_is_reported_as_not_found()
    {
        ExamWithPlacement();
        _items.GetDetailAsync(ItemId, Arg.Any<CancellationToken>()).Returns((ItemDetailDto?)null);

        var result = await Handler().HandleAsync(Command(), default);

        result.Error.Code.ShouldBe("item.not_found");
    }

    [Fact]
    public async Task A_choice_item_cannot_be_sent_to_the_marker()
    {
        ExamWithPlacement();
        _items.GetDetailAsync(ItemId, Arg.Any<CancellationToken>()).Returns(new ItemDetailDto
        {
            Summary = new ItemSummaryDto { Id = ItemId, Type = ItemType.MultipleChoiceSingleResponse },
        });

        var result = await Handler().HandleAsync(Command(), default);

        result.Error.Code.ShouldBe("marking.not_essay");
        result.Error.Type.ShouldBe(ErrorType.Conflict);
        await _marker.DidNotReceiveWithAnyArgs().MarkAsync(default!, default);
    }

    [Fact]
    public async Task An_essay_without_a_rubric_cannot_be_marked()
    {
        ExamWithPlacement();
        EssayItem(rubricGuidance: null);

        var result = await Handler().HandleAsync(Command(), default);

        result.Error.Code.ShouldBe("marking.rubric_missing");
        result.Error.Type.ShouldBe(ErrorType.Conflict);
    }

    [Fact]
    public async Task The_marker_receives_the_item_as_the_candidate_saw_it_and_the_placement_score()
    {
        ExamWithPlacement(effectiveScore: 4m);
        EssayItem();
        _marker.MarkAsync(Arg.Any<EssayMarkingRequest>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success(Proposal(4m)));

        var result = await Handler().HandleAsync(Command("The candidate's prose."), default);

        result.IsSuccess.ShouldBeTrue();
        await _marker.Received(1).MarkAsync(
            Arg.Is<EssayMarkingRequest>(request =>
                request.MaximumScore == 4m
                && request.ItemStem == "Explain why the square root of two is irrational."
                && request.CategoryName == "Foundations"
                && request.Difficulty == DifficultyLevel.Hard
                && request.RubricMinimumWords == 120
                && request.RubricMaximumWords == 350
                && request.SampleAnswer == "Assume the root equals p/q in lowest terms."
                && request.CandidateResponse == "The candidate's prose."),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task A_failed_marking_is_returned_as_it_is()
    {
        ExamWithPlacement();
        EssayItem();
        _marker.MarkAsync(Arg.Any<EssayMarkingRequest>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure<EssayMarkingDto>(Error.Unavailable("marking.declined", "Declined.")));

        var result = await Handler().HandleAsync(Command(), default);

        result.Error.Code.ShouldBe("marking.declined");
        result.Error.Type.ShouldBe(ErrorType.Unavailable);
    }

    [Fact]
    public async Task A_proposal_that_breaks_the_contract_is_a_failed_marking_not_a_mark()
    {
        ExamWithPlacement(effectiveScore: 4m);
        EssayItem();
        _marker.MarkAsync(Arg.Any<EssayMarkingRequest>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success(Proposal(5m)));

        var result = await Handler().HandleAsync(Command(), default);

        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe(EssayMarkingInvariants.ErrorCode);
        result.Error.Type.ShouldBe(ErrorType.Unavailable);
    }

    [Fact]
    public async Task A_valid_proposal_is_returned_to_the_caller()
    {
        ExamWithPlacement(effectiveScore: 4m);
        EssayItem();
        var proposal = Proposal(4m);
        _marker.MarkAsync(Arg.Any<EssayMarkingRequest>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success(proposal));

        var result = await Handler().HandleAsync(Command(), default);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBeSameAs(proposal);
    }

    [Fact]
    public void The_command_requires_the_exams_read_permission_and_nothing_more()
    {
        var permissions = typeof(MarkEssayResponseCommand)
            .GetCustomAttributes(typeof(Abstractions.Security.RequiresPermissionAttribute), inherit: false)
            .Cast<Abstractions.Security.RequiresPermissionAttribute>()
            .Select(attribute => attribute.Permission)
            .ToList();

        permissions.ShouldBe([Domain.Identity.Permissions.ExamsRead]);
    }

    [Fact]
    public void A_blank_response_is_rejected_before_anything_is_sent()
    {
        var validator = new MarkEssayResponseCommandValidator();

        var result = validator.Validate(Command("   "));

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(failure => failure.PropertyName == nameof(MarkEssayResponseCommand.CandidateResponse));
    }

    [Fact]
    public void A_response_longer_than_the_limit_is_rejected()
    {
        var validator = new MarkEssayResponseCommandValidator();

        var result = validator.Validate(
            Command(new string('x', MarkEssayResponseCommand.MaxCandidateResponseLength + 1)));

        result.IsValid.ShouldBeFalse();
    }

    [Fact]
    public void A_response_within_the_limit_is_accepted()
    {
        var validator = new MarkEssayResponseCommandValidator();

        validator.Validate(Command()).IsValid.ShouldBeTrue();
    }
}
