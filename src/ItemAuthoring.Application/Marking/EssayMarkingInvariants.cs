using System.Globalization;
using ItemAuthoring.Application.Common;
using ItemAuthoring.Application.Marking.Dtos;

namespace ItemAuthoring.Application.Marking;

/// <summary>
/// The arithmetic the output contract promises but the structured output API cannot enforce.
/// </summary>
/// <remarks>
/// The API guarantees the types, the enumerations and the required fields of a proposal; it does not
/// guarantee that the criterion points add up, lie within their bounds or respect the two decimal
/// places of the domain's <c>Points</c>. Those are checked here, in the application layer, so that a
/// proposal which fails them is treated as a failed marking rather than as a mark. The examiner never
/// receives a number that did not pass this contract.
/// </remarks>
public static class EssayMarkingInvariants
{
    /// <summary>The stable code reported when a proposal violates the contract.</summary>
    public const string ErrorCode = "marking.invalid";

    /// <summary>The tolerance applied when comparing sums, absorbing representation noise.</summary>
    public const decimal SumTolerance = 0.01m;

    /// <summary>Checks a proposal against the invariants of the output contract.</summary>
    /// <param name="proposal">The proposal to check.</param>
    /// <param name="maximumScore">The maximum score that was sent to the marker.</param>
    /// <returns>Success when every invariant holds.</returns>
    public static Result Validate(EssayMarkingDto proposal, decimal maximumScore)
    {
        ArgumentNullException.ThrowIfNull(proposal);

        var violation = FindViolation(proposal, maximumScore);
        return violation is null
            ? Result.Success()
            : Result.Failure(Error.Unavailable(
                ErrorCode,
                $"The marker's proposal did not satisfy the marking contract: {violation}"));
    }

    private static string? FindViolation(EssayMarkingDto proposal, decimal maximumScore)
    {
        if (proposal.MaximumScore != maximumScore)
        {
            return $"the maximum score was echoed as {Format(proposal.MaximumScore)} instead of {Format(maximumScore)}.";
        }

        if (proposal.AwardedScore < 0m || proposal.AwardedScore > maximumScore)
        {
            return $"the awarded score {Format(proposal.AwardedScore)} lies outside 0 to {Format(maximumScore)}.";
        }

        if (!HasAtMostTwoDecimals(proposal.AwardedScore))
        {
            return $"the awarded score {Format(proposal.AwardedScore)} has more than two decimal places.";
        }

        if (proposal.Criteria.Count == 0)
        {
            var excused = proposal.Flags.Contains(MarkingFlag.Blank)
                || proposal.Flags.Contains(MarkingFlag.OffTopic);
            if (!excused)
            {
                return "no criteria were reported and the response was not flagged as blank or off topic.";
            }

            return proposal.AwardedScore == 0m ? null : "a response without criteria must score 0.";
        }

        var awardedSum = 0m;
        var availableSum = 0m;
        for (var index = 0; index < proposal.Criteria.Count; index++)
        {
            var criterion = proposal.Criteria[index];
            var ordinal = index + 1;

            if (criterion.PointsAvailable < 0m)
            {
                return $"criterion {ordinal} carries negative points.";
            }

            if (criterion.PointsAwarded < 0m || criterion.PointsAwarded > criterion.PointsAvailable)
            {
                return $"criterion {ordinal} awards {Format(criterion.PointsAwarded)} of {Format(criterion.PointsAvailable)} points.";
            }

            if (!HasAtMostTwoDecimals(criterion.PointsAvailable) || !HasAtMostTwoDecimals(criterion.PointsAwarded))
            {
                return $"criterion {ordinal} uses more than two decimal places.";
            }

            awardedSum += criterion.PointsAwarded;
            availableSum += criterion.PointsAvailable;
        }

        if (Math.Abs(awardedSum - proposal.AwardedScore) > SumTolerance)
        {
            return $"the criterion points add up to {Format(awardedSum)}, not to the awarded score {Format(proposal.AwardedScore)}.";
        }

        if (Math.Abs(availableSum - maximumScore) > SumTolerance)
        {
            return $"the available points add up to {Format(availableSum)}, not to the maximum score {Format(maximumScore)}.";
        }

        return null;
    }

    private static bool HasAtMostTwoDecimals(decimal value) => decimal.Round(value, 2) == value;

    private static string Format(decimal value) => value.ToString("0.##", CultureInfo.InvariantCulture);
}
