using System.ComponentModel.DataAnnotations;

namespace ItemAuthoring.Infrastructure.Marking;

/// <summary>
/// The settings of the Claude-backed essay marker.
/// </summary>
/// <remarks>
/// The API key follows the same rules as the token signing key: never committed, supplied through
/// user secrets in development and through the environment in containers, and validated at start-up
/// so a missing key fails the process rather than the first marking. The remaining values are the
/// request parameters the prompt document fixes, exposed so a stronger model or a different length
/// policy can be compared without a code change.
/// </remarks>
public sealed class AnthropicOptions
{
    /// <summary>The configuration section these options are bound from.</summary>
    public const string SectionName = "Anthropic";

    /// <summary>The model the prompt document was written and costed for.</summary>
    public const string DefaultModel = "claude-haiku-5-5";

    /// <summary>The effort level recommended for strict instruction following on the default model.</summary>
    public const string DefaultEffort = "high";

    /// <summary>Room for the model's reasoning plus the JSON object.</summary>
    public const int DefaultMaxTokens = 16_000;

    /// <summary>The server-side timeout of one marking call, far below the SDK default of ten minutes.</summary>
    public const int DefaultTimeoutSeconds = 120;

    /// <summary>The length policy the domain implies: a recorded range, no penalty.</summary>
    public const string DefaultLengthPolicy =
        "Report the word count and whether it is inside the expected range. Do not deduct marks for length.";

    /// <summary>Gets or sets the Anthropic Console API key. Server-side only.</summary>
    [Required]
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>Gets or sets the model identifier the marker calls.</summary>
    [Required]
    public string Model { get; set; } = DefaultModel;

    /// <summary>Gets or sets the effort level, which controls how much the model thinks.</summary>
    [Required]
    [AllowedValues("low", "medium", "high", "xhigh", "max")]
    public string Effort { get; set; } = DefaultEffort;

    /// <summary>Gets or sets the output token ceiling; hitting it truncates the output and fails the marking.</summary>
    [Range(1_024, 128_000)]
    public int MaxTokens { get; set; } = DefaultMaxTokens;

    /// <summary>Gets or sets how long one marking call may take before it is abandoned.</summary>
    [Range(5, 600)]
    public int TimeoutSeconds { get; set; } = DefaultTimeoutSeconds;

    /// <summary>Gets or sets the sentence that tells the marker what to do about the response length.</summary>
    [Required]
    public string LengthPolicy { get; set; } = DefaultLengthPolicy;
}
