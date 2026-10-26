using FluentValidation;
using ItemAuthoring.Application.Abstractions.Marking;
using ItemAuthoring.Application.Abstractions.Messaging;
using ItemAuthoring.Application.Abstractions.Persistence;
using ItemAuthoring.Application.Abstractions.Security;
using ItemAuthoring.Application.Common;
using ItemAuthoring.Application.Marking.Dtos;
using ItemAuthoring.Domain.Identity;
using ItemAuthoring.Domain.Items;

namespace ItemAuthoring.Application.Marking.Commands;

/// <summary>Asks the AI marker to propose a mark for one essay response given during an exam sitting.</summary>
/// <remarks>
/// The response is addressed by its placement rather than by its item, so the score it is marked out
/// of is the placement's effective score — which honours an exam specific override — and not the
/// item's own maximum. Nothing about the sitting is persisted; the proposal lives in the page.
/// </remarks>
/// <param name="ExamId">The exam being sat.</param>
/// <param name="ExamItemId">The placement the response answers.</param>
/// <param name="CandidateResponse">The candidate's prose, verbatim.</param>
[RequiresPermission(Permissions.ExamsRead)]
public sealed record MarkEssayResponseCommand(
    Guid ExamId,
    Guid ExamItemId,
    string CandidateResponse) : ICommand<Result<EssayMarkingDto>>
{
    /// <summary>The inclusive maximum length of a response the marker accepts, in characters.</summary>
    public const int MaxCandidateResponseLength = 20_000;
}

/// <summary>Validates <see cref="MarkEssayResponseCommand"/>.</summary>
/// <remarks>
/// A blank response is rejected here rather than sent to the marker: there is nothing to mark, the
/// "Award points" field already defaults to zero, and a request that cannot change the outcome should
/// not cost a call.
/// </remarks>
public sealed class MarkEssayResponseCommandValidator : AbstractValidator<MarkEssayResponseCommand>
{
    /// <summary>Initializes a new instance of the <see cref="MarkEssayResponseCommandValidator"/> class.</summary>
    public MarkEssayResponseCommandValidator()
    {
        RuleFor(command => command.ExamId).NotEmpty();
        RuleFor(command => command.ExamItemId).NotEmpty();
        RuleFor(command => command.CandidateResponse)
            .NotEmpty()
            .MaximumLength(MarkEssayResponseCommand.MaxCandidateResponseLength);
    }
}

/// <summary>Handles <see cref="MarkEssayResponseCommand"/>.</summary>
/// <remarks>
/// The handler reads the item through the same read store the launch page read it from, so the
/// response is marked against the stem and rubric the candidate actually saw, and it validates the
/// proposal against the output contract before returning it. Every failure — a missing placement, a
/// non-essay item, a declined or malformed marking — leaves the essay unmarked, exactly as today.
/// </remarks>
/// <param name="exams">The read side of the exam builder.</param>
/// <param name="items">The read side of the item bank.</param>
/// <param name="marker">The marker that proposes the mark.</param>
internal sealed class MarkEssayResponseCommandHandler(
    IExamReadStore exams,
    IItemReadStore items,
    IEssayMarker marker)
    : IRequestHandler<MarkEssayResponseCommand, Result<EssayMarkingDto>>
{
    /// <inheritdoc />
    public async Task<Result<EssayMarkingDto>> HandleAsync(
        MarkEssayResponseCommand request,
        CancellationToken cancellationToken)
    {
        var exam = await exams.GetDetailAsync(request.ExamId, cancellationToken);
        if (exam is null)
        {
            return Result.Failure<EssayMarkingDto>(
                Error.NotFound("exam.not_found", "The exam does not exist."));
        }

        var placement = exam.Sections
            .SelectMany(section => section.Items)
            .FirstOrDefault(candidate => candidate.Id == request.ExamItemId);
        if (placement is null)
        {
            return Result.Failure<EssayMarkingDto>(Error.NotFound(
                "exam.item_not_found",
                "The exam does not contain that item placement."));
        }

        var item = await items.GetDetailAsync(placement.ItemId, cancellationToken);
        if (item is null)
        {
            return Result.Failure<EssayMarkingDto>(
                Error.NotFound("item.not_found", "The item does not exist."));
        }

        if (item.Summary.Type is not ItemType.Essay)
        {
            return Result.Failure<EssayMarkingDto>(Error.Conflict(
                "marking.not_essay",
                "Only essay responses can be marked by the AI marker; choice items are marked from the key."));
        }

        if (item.RubricGuidance is null || item.RubricMinimumWords is null || item.RubricMaximumWords is null)
        {
            return Result.Failure<EssayMarkingDto>(Error.Conflict(
                "marking.rubric_missing",
                "The essay item has no rubric to mark against."));
        }

        var proposal = await marker.MarkAsync(
            new EssayMarkingRequest(
                item.Summary.Stem,
                item.Summary.CategoryName,
                item.Summary.Difficulty,
                placement.EffectiveScore,
                item.RubricGuidance,
                item.RubricMinimumWords.Value,
                item.RubricMaximumWords.Value,
                item.SampleAnswer,
                request.CandidateResponse),
            cancellationToken);

        if (proposal.IsFailure)
        {
            return proposal;
        }

        var contract = EssayMarkingInvariants.Validate(proposal.Value, placement.EffectiveScore);
        return contract.IsFailure
            ? Result.Failure<EssayMarkingDto>(contract.Error)
            : proposal;
    }
}
