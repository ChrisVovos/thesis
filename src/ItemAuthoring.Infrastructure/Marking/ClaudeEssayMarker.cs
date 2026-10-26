using System.Text.Json;
using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Messages;
using ItemAuthoring.Application.Abstractions.Marking;
using ItemAuthoring.Application.Common;
using ItemAuthoring.Application.Marking;
using ItemAuthoring.Application.Marking.Dtos;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ItemAuthoring.Infrastructure.Marking;

/// <summary>
/// The <see cref="IEssayMarker"/> that asks Claude for a proposal.
/// </summary>
/// <remarks>
/// <para>
/// One request per response, built exactly as <c>documentation/essay-ai-marking-prompt.md</c>
/// specifies: the static system prompt as a cached prefix, the item block and the candidate block as
/// two text blocks of one user message, the output constrained to the contract's JSON schema, and the
/// depth of reasoning controlled through effort rather than a token budget. Nothing the model rejects
/// — sampling parameters, an assistant prefill, a server-side fallback — is sent.
/// </para>
/// <para>
/// Every way the call can go wrong — the model declines, the output is cut off, the service cannot be
/// reached, the JSON does not read — ends in the same failed result, so the essay stays unmarked and
/// the examiner marks it by hand. AI marking never degrades into a wrong number.
/// </para>
/// </remarks>
/// <param name="client">The Anthropic client, which holds the API key.</param>
/// <param name="options">The marker settings.</param>
/// <param name="logger">The logger.</param>
internal sealed class ClaudeEssayMarker(
    IAnthropicClient client,
    IOptions<AnthropicOptions> options,
    ILogger<ClaudeEssayMarker> logger) : IEssayMarker
{
    private static readonly Lazy<Dictionary<string, JsonElement>> Schema = new(
        () => JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(EssayMarkingPrompt.OutputSchema)
            ?? throw new InvalidOperationException("The output schema resource is empty."));

    private readonly AnthropicOptions _options = options.Value;

    /// <inheritdoc />
    public async Task<Result<EssayMarkingDto>> MarkAsync(
        EssayMarkingRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var prompt = EssayMarkingPrompt.Build(request, _options.LengthPolicy);
        var parameters = new MessageCreateParams
        {
            Model = _options.Model,
            MaxTokens = _options.MaxTokens,
            OutputConfig = new OutputConfig
            {
                Effort = ToEffort(_options.Effort),
                Format = new JsonOutputFormat { Schema = Schema.Value },
            },
            System = new List<TextBlockParam>
            {
                new()
                {
                    Text = EssayMarkingPrompt.SystemPrompt,
                    CacheControl = new CacheControlEphemeral(),
                },
            },
            Messages =
            [
                new UserMessageParam
                {
                    Content = new List<ContentBlockParam>
                    {
                        new TextBlockParam { Text = prompt.ItemBlock },
                        new TextBlockParam { Text = prompt.ResponseBlock },
                    },
                },
            ],
        };

        Message response;
        try
        {
            response = await client.Messages.Create(parameters, cancellationToken);
        }
        catch (AnthropicException exception)
        {
            logger.LogWarning(exception, "The marking request to {Model} failed.", _options.Model);
            return Unavailable(
                "marking.unavailable",
                "The marker could not be reached. Mark the response by hand.");
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "The marking request to {Model} could not be sent.", _options.Model);
            return Unavailable(
                "marking.unavailable",
                "The marker could not be reached. Mark the response by hand.");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(
                "The marking request to {Model} timed out after {TimeoutSeconds} seconds.",
                _options.Model,
                _options.TimeoutSeconds);
            return Unavailable(
                "marking.unavailable",
                "The marker did not answer in time. Mark the response by hand.");
        }

        logger.LogInformation(
            "Marking request {MessageId} to {Model} stopped with {StopReason} after {InputTokens} input, "
            + "{CacheReadTokens} cached and {OutputTokens} output tokens.",
            response.ID,
            response.Model,
            response.StopReason,
            response.Usage.InputTokens,
            response.Usage.CacheReadInputTokens,
            response.Usage.OutputTokens);

        if (response.StopReason == "refusal")
        {
            logger.LogWarning(
                "The marker declined the request ({Category}): {Explanation}",
                response.StopDetails?.Category,
                response.StopDetails?.Explanation);
            return Unavailable(
                "marking.declined",
                "The marker declined to mark this response. Mark it by hand.");
        }

        if (response.StopReason != "end_turn")
        {
            return Unavailable(
                "marking.incomplete",
                "The marker did not finish its proposal. Mark the response by hand.");
        }

        // Read the content by type, not by position: the response may begin with thinking blocks
        // whose text is empty.
        var text = response.Content
            .Select(block => block.TryPickText(out var textBlock) ? textBlock : null)
            .FirstOrDefault(block => block is not null);

        return text is null
            ? Unavailable(
                EssayMarkingInvariants.ErrorCode,
                "The marker returned no proposal text. Mark the response by hand.")
            : EssayMarkingResponseParser.Parse(text.Text);
    }

    private static Result<EssayMarkingDto> Unavailable(string code, string message)
        => Result.Failure<EssayMarkingDto>(Error.Unavailable(code, message));

    private static Effort ToEffort(string effort) => effort.ToUpperInvariant() switch
    {
        "LOW" => Effort.Low,
        "MEDIUM" => Effort.Medium,
        "HIGH" => Effort.High,
        "XHIGH" => Effort.Xhigh,
        "MAX" => Effort.Max,
        _ => throw new InvalidOperationException($"'{effort}' is not an effort level."),
    };
}
