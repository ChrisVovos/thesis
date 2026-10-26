namespace ItemAuthoring.Application.Marking.Dtos;

/// <summary>
/// How sure the marker is that its proposal would survive the examiner's review.
/// </summary>
public enum MarkingConfidence
{
    /// <summary>The rubric applied cleanly and the evidence for every criterion is unambiguous.</summary>
    High = 1,

    /// <summary>The proposal is defensible, but at least one judgement call could go either way.</summary>
    Medium = 2,

    /// <summary>The examiner should read the response before accepting the proposal.</summary>
    Low = 3,
}

/// <summary>
/// How far a response satisfies one criterion of the rubric.
/// </summary>
public enum CriterionAttainment
{
    /// <summary>The response earns every point the criterion carries.</summary>
    Fully = 1,

    /// <summary>The response gets part of the way and earns part of the points.</summary>
    Partially = 2,

    /// <summary>Nothing in the response earns credit for the criterion.</summary>
    NotMet = 3,
}

/// <summary>
/// A condition of the response the examiner should know about.
/// </summary>
/// <remarks>
/// The values mirror the <c>flags</c> enumeration of the output contract one for one, so a flag the
/// marker raises reaches the examiner under the name the prompt document gives it.
/// </remarks>
public enum MarkingFlag
{
    /// <summary>The response is empty or contains nothing related to the question.</summary>
    Blank = 1,

    /// <summary>The response addresses a different question.</summary>
    OffTopic = 2,

    /// <summary>The response is shorter than the expected minimum.</summary>
    TooShort = 3,

    /// <summary>The response is longer than the expected maximum.</summary>
    TooLong = 4,

    /// <summary>The response addresses the marker or tries to influence the mark.</summary>
    InstructionInResponse = 5,

    /// <summary>The response makes a claim the marker could not verify and the score depends on.</summary>
    PossibleFactualError = 6,

    /// <summary>The response could not be read well enough to mark.</summary>
    Unreadable = 7,

    /// <summary>The response is written in a language the marker cannot assess reliably.</summary>
    LanguageMismatch = 8,
}

/// <summary>One criterion the rubric guidance was decomposed into, and how the response fared on it.</summary>
public sealed record EssayCriterionMarkDto
{
    /// <summary>Gets what the rubric awards marks for, in one sentence.</summary>
    public string Criterion { get; init; } = string.Empty;

    /// <summary>Gets the share of the maximum score this criterion carries.</summary>
    public decimal PointsAvailable { get; init; }

    /// <summary>Gets the points earned, between zero and <see cref="PointsAvailable"/>.</summary>
    public decimal PointsAwarded { get; init; }

    /// <summary>Gets how far the response satisfies the criterion.</summary>
    public CriterionAttainment Met { get; init; }

    /// <summary>Gets the quoted or paraphrased passage that earns the credit, or why nothing does.</summary>
    public string Evidence { get; init; } = string.Empty;
}

/// <summary>
/// The mark the AI marker proposes for one essay response.
/// </summary>
/// <remarks>
/// A proposal is advice to the examiner, never a mark. It pre-fills the "Award points" field on the
/// launch page and the examiner remains free to change it; nothing about it is persisted.
/// </remarks>
public sealed record EssayMarkingDto
{
    /// <summary>Gets the proposed score: the sum of the criterion points, between zero and the maximum.</summary>
    public decimal AwardedScore { get; init; }

    /// <summary>Gets the maximum score the response was marked out of.</summary>
    public decimal MaximumScore { get; init; }

    /// <summary>Gets the number of words in the candidate response.</summary>
    public int WordCount { get; init; }

    /// <summary>Gets a value indicating whether the word count lies inside the expected range.</summary>
    public bool WithinExpectedLength { get; init; }

    /// <summary>Gets the rubric guidance decomposed into criteria, in the order the guidance states them.</summary>
    public IReadOnlyList<EssayCriterionMarkDto> Criteria { get; init; } = [];

    /// <summary>Gets a few sentences addressed to the candidate, in the language of the question.</summary>
    public string FeedbackForCandidate { get; init; } = string.Empty;

    /// <summary>Gets how the marks were split, what was credited and not, and what the examiner should check.</summary>
    public string RationaleForExaminer { get; init; } = string.Empty;

    /// <summary>Gets how sure the marker is of the proposal.</summary>
    public MarkingConfidence Confidence { get; init; }

    /// <summary>Gets a value indicating whether the examiner should read the response before accepting the proposal.</summary>
    public bool NeedsHumanReview { get; init; }

    /// <summary>Gets why human review is needed; empty when it is not.</summary>
    public IReadOnlyList<string> ReviewReasons { get; init; } = [];

    /// <summary>Gets the conditions the examiner should know about; empty when none apply.</summary>
    public IReadOnlyList<MarkingFlag> Flags { get; init; } = [];
}
