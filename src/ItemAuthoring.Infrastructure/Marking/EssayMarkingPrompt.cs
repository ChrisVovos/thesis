using System.Globalization;
using System.Text.RegularExpressions;
using ItemAuthoring.Application.Abstractions.Marking;
using ItemAuthoring.Domain.Items;

namespace ItemAuthoring.Infrastructure.Marking;

/// <summary>
/// Fills the prompt template the marker is sent.
/// </summary>
/// <remarks>
/// The system prompt, the user message template and the output schema are embedded resources copied
/// verbatim from <c>documentation/essay-ai-marking-prompt.md</c>, and a test compares the two, so the
/// document and the request cannot drift apart. Placeholders are filled in a single pass, so a value
/// that happens to contain <c>{{...}}</c> is inserted as text rather than expanded.
/// </remarks>
internal static partial class EssayMarkingPrompt
{
    /// <summary>The closing delimiter a response must not be able to forge.</summary>
    public const string CandidateResponseClosingTag = "</candidate_response>";

    private const string SampleAnswerElement = "<sample_answer>\n{{sample_answer}}\n</sample_answer>\n";
    private const string BlockSeparator = "\n\n";
    private const string ResponseBlockStart = "<candidate_response>";

    /// <summary>Gets the static system prompt, identical on every request.</summary>
    public static string SystemPrompt { get; } = ReadResource("system-prompt.txt");

    /// <summary>Gets the user message template with its <c>{{placeholders}}</c> unfilled.</summary>
    public static string UserMessageTemplate { get; } = ReadResource("user-message.txt");

    /// <summary>Gets the JSON schema the response is constrained to.</summary>
    public static string OutputSchema { get; } = ReadResource("output-schema.json");

    /// <summary>Fills the user message template for one response.</summary>
    /// <param name="request">The item, the score and the response to mark.</param>
    /// <param name="lengthPolicy">The configured sentence about response length.</param>
    /// <returns>The item block, which is stable across responses to the same item, and the response block.</returns>
    public static EssayMarkingPromptText Build(EssayMarkingRequest request, string lengthPolicy)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(lengthPolicy);

        var split = UserMessageTemplate.IndexOf(BlockSeparator + ResponseBlockStart, StringComparison.Ordinal);
        if (split < 0)
        {
            throw new InvalidOperationException(
                "The user message template does not contain a candidate response block.");
        }

        var itemTemplate = UserMessageTemplate[..split];
        var responseTemplate = UserMessageTemplate[(split + BlockSeparator.Length)..];

        var sampleAnswer = Normalize(request.SampleAnswer);
        if (sampleAnswer is null)
        {
            itemTemplate = itemTemplate.Replace(SampleAnswerElement, string.Empty, StringComparison.Ordinal);
        }

        var values = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["item_stem"] = request.ItemStem.Trim(),
            ["category_name"] = request.CategoryName.Trim(),
            ["difficulty"] = request.Difficulty.ToString(),
            ["difficulty_description"] = DescribeDifficulty(request.Difficulty),
            ["maximum_score"] = request.MaximumScore.ToString("0.##", CultureInfo.InvariantCulture),
            ["rubric_guidance"] = request.RubricGuidance.Trim(),
            ["rubric_minimum_words"] = request.RubricMinimumWords.ToString(CultureInfo.InvariantCulture),
            ["rubric_maximum_words"] = request.RubricMaximumWords.ToString(CultureInfo.InvariantCulture),
            ["sample_answer"] = sampleAnswer ?? string.Empty,
            ["length_policy"] = lengthPolicy.Trim(),
            ["candidate_response"] = SanitizeCandidateResponse(request.CandidateResponse),
        };

        return new EssayMarkingPromptText(Fill(itemTemplate, values), Fill(responseTemplate, values));
    }

    /// <summary>The meaning of a difficulty level, as the prompt document tabulates it.</summary>
    /// <param name="difficulty">The level to describe.</param>
    /// <returns>One sentence.</returns>
    public static string DescribeDifficulty(DifficultyLevel difficulty) => difficulty switch
    {
        DifficultyLevel.VeryEasy => "Recall of a single fact.",
        DifficultyLevel.Easy => "Straightforward application of a single concept.",
        DifficultyLevel.Medium => "Application of a concept in a familiar context.",
        DifficultyLevel.Hard => "Analysis across several concepts.",
        DifficultyLevel.VeryHard => "Synthesis or evaluation in an unfamiliar context.",
        _ => throw new ArgumentOutOfRangeException(nameof(difficulty), difficulty, "Unknown difficulty level."),
    };

    /// <summary>
    /// Trims the response and removes any literal closing delimiter, so the response cannot close
    /// its own element and address the marker from outside it.
    /// </summary>
    /// <param name="candidateResponse">The response as entered.</param>
    /// <returns>The text that is inserted between the delimiters.</returns>
    public static string SanitizeCandidateResponse(string candidateResponse)
    {
        ArgumentNullException.ThrowIfNull(candidateResponse);
        return candidateResponse
            .Trim()
            .Replace(CandidateResponseClosingTag, string.Empty, StringComparison.OrdinalIgnoreCase);
    }

    private static string Fill(string template, Dictionary<string, string> values)
        => PlaceholderPattern().Replace(template, match =>
            values.TryGetValue(match.Groups["name"].Value, out var value)
                ? value
                : throw new InvalidOperationException(
                    $"The prompt template uses an unknown placeholder '{match.Value}'."));

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string ReadResource(string fileName)
    {
        var resourceName = $"Marking/Prompts/{fileName}";
        using var stream = typeof(EssayMarkingPrompt).Assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"The embedded prompt resource '{resourceName}' is missing.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().ReplaceLineEndings("\n").TrimEnd('\n');
    }

    [GeneratedRegex(@"\{\{(?<name>[a-z_]+)\}\}", RegexOptions.CultureInvariant)]
    private static partial Regex PlaceholderPattern();
}

/// <summary>The filled user message, split into the two text blocks the request sends.</summary>
/// <param name="ItemBlock">The <c>&lt;item&gt;</c> element, stable across responses to the same item.</param>
/// <param name="ResponseBlock">The <c>&lt;candidate_response&gt;</c> element and the closing instruction.</param>
internal sealed record EssayMarkingPromptText(string ItemBlock, string ResponseBlock)
{
    /// <summary>Gets the whole message as the model reads it.</summary>
    public string FullText => ItemBlock + "\n\n" + ResponseBlock;
}
