using System.Text.Json;
using System.Text.Json.Serialization;
using ItemAuthoring.Application.Common;
using ItemAuthoring.Application.Marking;
using ItemAuthoring.Application.Marking.Dtos;

namespace ItemAuthoring.Infrastructure.Marking;

/// <summary>
/// Reads the JSON object the marker returns into the application's proposal shape.
/// </summary>
/// <remarks>
/// The wire names are the snake_case names of the output contract. The enumerations are mapped
/// explicitly rather than by convention, so an unexpected value is a failed marking rather than a
/// silently defaulted one.
/// </remarks>
internal static class EssayMarkingResponseParser
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        NumberHandling = JsonNumberHandling.Strict,
    };

    /// <summary>Parses the text block of a marking response.</summary>
    /// <param name="json">The JSON object the model produced.</param>
    /// <returns>The proposal, or why the text could not be read as one.</returns>
    public static Result<EssayMarkingDto> Parse(string json)
    {
        ArgumentNullException.ThrowIfNull(json);

        Payload? payload;
        try
        {
            payload = JsonSerializer.Deserialize<Payload>(json, Options);
        }
        catch (JsonException exception)
        {
            return Invalid($"the response was not valid JSON ({exception.Message}).");
        }

        if (payload is null)
        {
            return Invalid("the response was empty.");
        }

        if (payload.Criteria is null
            || payload.ReviewReasons is null
            || payload.Flags is null
            || payload.FeedbackForCandidate is null
            || payload.RationaleForExaminer is null)
        {
            return Invalid("a required field was missing.");
        }

        if (!TryMapConfidence(payload.Confidence, out var confidence))
        {
            return Invalid($"'{payload.Confidence}' is not a confidence level.");
        }

        var criteria = new List<EssayCriterionMarkDto>(payload.Criteria.Count);
        foreach (var criterion in payload.Criteria)
        {
            if (criterion?.Criterion is null || criterion.Evidence is null)
            {
                return Invalid("a criterion was incomplete.");
            }

            if (!TryMapAttainment(criterion.Met, out var met))
            {
                return Invalid($"'{criterion.Met}' is not an attainment level.");
            }

            criteria.Add(new EssayCriterionMarkDto
            {
                Criterion = criterion.Criterion,
                PointsAvailable = criterion.PointsAvailable,
                PointsAwarded = criterion.PointsAwarded,
                Met = met,
                Evidence = criterion.Evidence,
            });
        }

        var flags = new List<MarkingFlag>(payload.Flags.Count);
        foreach (var flag in payload.Flags)
        {
            if (!TryMapFlag(flag, out var mapped))
            {
                return Invalid($"'{flag}' is not a known flag.");
            }

            flags.Add(mapped);
        }

        return Result.Success(new EssayMarkingDto
        {
            AwardedScore = payload.AwardedScore,
            MaximumScore = payload.MaximumScore,
            WordCount = payload.WordCount,
            WithinExpectedLength = payload.WithinExpectedLength,
            Criteria = criteria,
            FeedbackForCandidate = payload.FeedbackForCandidate,
            RationaleForExaminer = payload.RationaleForExaminer,
            Confidence = confidence,
            NeedsHumanReview = payload.NeedsHumanReview,
            ReviewReasons = payload.ReviewReasons,
            Flags = flags,
        });
    }

    private static Result<EssayMarkingDto> Invalid(string reason)
        => Result.Failure<EssayMarkingDto>(Error.Unavailable(
            EssayMarkingInvariants.ErrorCode,
            $"The marker's proposal could not be read: {reason}"));

    private static bool TryMapConfidence(string? value, out MarkingConfidence confidence)
    {
        confidence = value switch
        {
            "high" => MarkingConfidence.High,
            "medium" => MarkingConfidence.Medium,
            "low" => MarkingConfidence.Low,
            _ => default,
        };
        return confidence != default;
    }

    private static bool TryMapAttainment(string? value, out CriterionAttainment attainment)
    {
        attainment = value switch
        {
            "fully" => CriterionAttainment.Fully,
            "partially" => CriterionAttainment.Partially,
            "not_met" => CriterionAttainment.NotMet,
            _ => default,
        };
        return attainment != default;
    }

    private static bool TryMapFlag(string? value, out MarkingFlag flag)
    {
        flag = value switch
        {
            "blank" => MarkingFlag.Blank,
            "off_topic" => MarkingFlag.OffTopic,
            "too_short" => MarkingFlag.TooShort,
            "too_long" => MarkingFlag.TooLong,
            "instruction_in_response" => MarkingFlag.InstructionInResponse,
            "possible_factual_error" => MarkingFlag.PossibleFactualError,
            "unreadable" => MarkingFlag.Unreadable,
            "language_mismatch" => MarkingFlag.LanguageMismatch,
            _ => default,
        };
        return flag != default;
    }

    private sealed record Payload(
        decimal AwardedScore,
        decimal MaximumScore,
        int WordCount,
        bool WithinExpectedLength,
        IReadOnlyList<CriterionPayload?>? Criteria,
        string? FeedbackForCandidate,
        string? RationaleForExaminer,
        string? Confidence,
        bool NeedsHumanReview,
        IReadOnlyList<string>? ReviewReasons,
        IReadOnlyList<string>? Flags);

    private sealed record CriterionPayload(
        string? Criterion,
        decimal PointsAvailable,
        decimal PointsAwarded,
        string? Met,
        string? Evidence);
}
