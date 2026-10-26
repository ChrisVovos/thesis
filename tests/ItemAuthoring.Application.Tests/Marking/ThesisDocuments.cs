using System.Text.RegularExpressions;

namespace ItemAuthoring.Application.Tests.Marking;

/// <summary>
/// Reads the fenced blocks of the prompt document, which the embedded prompt resources must match.
/// </summary>
/// <remarks>
/// The document is the single source of truth for what the marker is sent. These helpers let the
/// tests hold the code to it, so a change to either without the other fails the build.
/// </remarks>
internal static class ThesisDocuments
{
    /// <summary>The prompt document, relative to the repository root.</summary>
    public const string PromptDocument = "documentation/essay-ai-marking-prompt.md";

    /// <summary>Gets the directory that holds the solution file.</summary>
    public static string RepositoryRoot { get; } = FindRepositoryRoot();

    /// <summary>Reads the prompt document with normalized line endings.</summary>
    /// <returns>The Markdown text.</returns>
    public static string ReadPromptDocument()
        => File.ReadAllText(Path.Combine(RepositoryRoot, PromptDocument)).ReplaceLineEndings("\n");

    /// <summary>Extracts the first fenced block of a language that follows a heading.</summary>
    /// <param name="markdown">The document text.</param>
    /// <param name="heading">The heading text to search from.</param>
    /// <param name="language">The fence language, for example <c>text</c> or <c>json</c>.</param>
    /// <returns>The block body without the fences.</returns>
    public static string FencedBlockAfter(string markdown, string heading, string language)
    {
        var start = markdown.IndexOf(heading, StringComparison.Ordinal);
        if (start < 0)
        {
            throw new InvalidOperationException($"The heading '{heading}' was not found in the document.");
        }

        var fence = new Regex(
            "```" + Regex.Escape(language) + "\n(?<body>.*?)\n```",
            RegexOptions.Singleline | RegexOptions.CultureInvariant);
        var match = fence.Match(markdown, start);
        if (!match.Success)
        {
            throw new InvalidOperationException($"No ```{language} block follows the heading '{heading}'.");
        }

        return match.Groups["body"].Value;
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "ItemAuthoring.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName
            ?? throw new InvalidOperationException(
                "The repository root (the directory holding ItemAuthoring.slnx) was not found above the test output.");
    }
}
