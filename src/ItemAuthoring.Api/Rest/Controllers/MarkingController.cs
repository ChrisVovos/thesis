using Asp.Versioning;
using ItemAuthoring.Application.Abstractions.Messaging;
using ItemAuthoring.Application.Marking.Commands;
using ItemAuthoring.Application.Marking.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace ItemAuthoring.Api.Rest.Controllers;

/// <summary>
/// AI marking of essay responses.
/// </summary>
/// <remarks>
/// A marking is a computation on a placement of the exam, not a stored resource, so it is modelled as
/// a <c>POST</c> to a processing sub-resource of the placement that returns the proposal in the body.
/// The command is the one the GraphQL mutation dispatches, so both surfaces run the same handler, the
/// same validation and the same marker.
/// </remarks>
/// <param name="sender">The request dispatcher.</param>
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/exams/{examId:guid}/items/{examItemId:guid}/marking")]
public sealed class MarkingController(ISender sender) : ApiControllerBase(sender)
{
    /// <summary>Asks the AI marker to propose a mark for an essay response.</summary>
    /// <param name="examId">The identity of the exam being sat.</param>
    /// <param name="examItemId">The identity of the placement the response answers.</param>
    /// <param name="command">The candidate response.</param>
    /// <param name="cancellationToken">Propagates notification that the operation should be cancelled.</param>
    /// <returns>The proposed mark with its per-criterion breakdown, feedback and rationale.</returns>
    [HttpPost(Name = nameof(MarkEssayResponse))]
    [ProducesResponseType(typeof(EssayMarkingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> MarkEssayResponse(
        Guid examId,
        Guid examItemId,
        [FromBody] MarkEssayResponseCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        return Respond(await Sender.SendAsync(
            command with { ExamId = examId, ExamItemId = examItemId },
            cancellationToken));
    }
}
