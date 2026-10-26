using HotChocolate;
using HotChocolate.Types;
using ItemAuthoring.Application.Abstractions.Messaging;
using ItemAuthoring.Application.Marking.Commands;
using ItemAuthoring.Application.Marking.Dtos;

namespace ItemAuthoring.Api.GraphQL;

/// <summary>
/// The AI marking mutation, merged into the root mutation type.
/// </summary>
/// <remarks>
/// The field forwards the same command the REST endpoint forwards, so a proposal requested over
/// GraphQL and one requested over REST are produced by the same handler, the same marker and the same
/// prompt; the comparative study therefore covers the new use case like every other.
/// </remarks>
[ExtendObjectType<Mutation>]
public sealed class MarkingMutation
{
    /// <summary>Asks the AI marker to propose a mark for an essay response.</summary>
    /// <param name="input">The placement and the candidate response.</param>
    /// <param name="sender">The request dispatcher.</param>
    /// <param name="cancellationToken">Propagates notification that the operation should be cancelled.</param>
    /// <returns>The proposed mark with its per-criterion breakdown, feedback and rationale.</returns>
    public async Task<EssayMarkingDto> MarkEssayResponse(
        MarkEssayResponseCommand input,
        [Service] ISender sender,
        CancellationToken cancellationToken)
        => (await sender.SendAsync(input, cancellationToken)).UnwrapOrThrow();
}
