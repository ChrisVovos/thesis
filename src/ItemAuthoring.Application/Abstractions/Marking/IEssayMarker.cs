using ItemAuthoring.Application.Common;
using ItemAuthoring.Application.Marking.Dtos;
using ItemAuthoring.Domain.Items;

namespace ItemAuthoring.Application.Abstractions.Marking;

/// <summary>
/// Everything the marker needs to mark one candidate response: the item exactly as the candidate
/// saw it, the score the placement is worth, and the response itself.
/// </summary>
/// <param name="ItemStem">The question exactly as shown to the candidate.</param>
/// <param name="CategoryName">The subject context, for example <c>Foundations</c>.</param>
/// <param name="Difficulty">The cognitive demand of the item.</param>
/// <param name="MaximumScore">The score the placement is worth in this exam, honouring any override.</param>
/// <param name="RubricGuidance">The prose guidance the author wrote.</param>
/// <param name="RubricMinimumWords">The lower bound of the expected length.</param>
/// <param name="RubricMaximumWords">The upper bound of the expected length.</param>
/// <param name="SampleAnswer">The optional exemplar answer; <see langword="null"/> when none was authored.</param>
/// <param name="CandidateResponse">The candidate's prose, verbatim.</param>
public sealed record EssayMarkingRequest(
    string ItemStem,
    string CategoryName,
    DifficultyLevel Difficulty,
    decimal MaximumScore,
    string RubricGuidance,
    int RubricMinimumWords,
    int RubricMaximumWords,
    string? SampleAnswer,
    string CandidateResponse);

/// <summary>
/// Proposes a mark for an essay response.
/// </summary>
/// <remarks>
/// The application layer depends on this abstraction alone. The implementation that calls Claude lives
/// in the infrastructure layer together with the API key, which is what keeps the key out of the
/// application project, the client, the OpenAPI document and the GraphQL schema. A failed marking —
/// declined, truncated, unreachable or unparseable — is returned as a failed result carrying an
/// <see cref="ErrorType.Unavailable"/> error, never as a number.
/// </remarks>
public interface IEssayMarker
{
    /// <summary>Asks the marker for a proposal.</summary>
    /// <param name="request">The item, the score and the response to mark.</param>
    /// <param name="cancellationToken">Propagates notification that the operation should be cancelled.</param>
    /// <returns>The proposal, or the reason none could be produced.</returns>
    Task<Result<EssayMarkingDto>> MarkAsync(
        EssayMarkingRequest request,
        CancellationToken cancellationToken = default);
}
