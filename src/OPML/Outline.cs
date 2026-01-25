using System.Collections.Immutable;

namespace Rocket.OPML;

/// <summary>
/// Represents an outline element in an OPML document.
/// </summary>
public sealed record Outline
{
    /// <summary>
    /// Gets the display text for the outline (HTML entity decoded).
    /// </summary>
    public required string Text { get; init; }

    /// <summary>
    /// Gets the raw XML-encoded text.
    /// </summary>
    public string? TextRaw { get; init; }

    /// <summary>
    /// Gets the type of outline (e.g., "rss", "link", "include").
    /// </summary>
    public string? Type { get; init; }

    /// <summary>
    /// Gets a value indicating whether the outline is a comment.
    /// </summary>
    public bool? IsComment { get; init; }

    /// <summary>
    /// Gets a value indicating whether the outline is a breakpoint.
    /// </summary>
    public bool? IsBreakpoint { get; init; }

    /// <summary>
    /// Gets the creation date of the outline.
    /// </summary>
    public DateTimeOffset? Created { get; init; }

    /// <summary>
    /// Gets the categories for the outline.
    /// </summary>
    public ImmutableList<Category> Categories { get; init; } = [];

    /// <summary>
    /// Gets the XML URL (typically for RSS feeds).
    /// </summary>
    public OpmlUrl? XmlUrl { get; init; }

    /// <summary>
    /// Gets the HTML URL (typically for web pages).
    /// </summary>
    public OpmlUrl? HtmlUrl { get; init; }

    /// <summary>
    /// Gets the URL for the outline.
    /// </summary>
    public OpmlUrl? Url { get; init; }

    /// <summary>
    /// Gets the description of the outline.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// Gets the language of the outline content.
    /// </summary>
    public string? Language { get; init; }

    /// <summary>
    /// Gets the title of the outline.
    /// </summary>
    public string? Title { get; init; }

    /// <summary>
    /// Gets the version of the outline.
    /// </summary>
    public string? Version { get; init; }

    /// <summary>
    /// Gets the child outlines.
    /// </summary>
    public ImmutableList<Outline> Children { get; init; } = [];

    /// <summary>
    /// Gets custom attributes not defined in the OPML spec.
    /// </summary>
    public ImmutableDictionary<string, string> CustomAttributes { get; init; } = ImmutableDictionary<string, string>.Empty;

    /// <summary>
    /// Creates a new outline with the specified text.
    /// </summary>
    public static Outline Create(string text) => new() { Text = text };

    /// <summary>
    /// Creates a new outline with the specified text and type.
    /// </summary>
    public static Outline Create(string text, string type) => new() { Text = text, Type = type };
}
