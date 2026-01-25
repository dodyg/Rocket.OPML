using System.Collections.Immutable;

namespace Rocket.OPML;

/// <summary>
/// Represents the head section of an OPML document containing metadata.
/// </summary>
public sealed record Head(
    string? Title,
    Head.Dates DateInfo,
    Head.Owner OwnerInfo,
    Head.Window WindowState,
    string? Docs,
    ImmutableDictionary<string, string> CustomElements)
{
    /// <summary>
    /// Creates an empty Head with default values.
    /// </summary>
    public static Head Empty { get; } = new(
        Title: null,
        DateInfo: Dates.Empty,
        OwnerInfo: Owner.Empty,
        WindowState: Window.Empty,
        Docs: null,
        CustomElements: ImmutableDictionary<string, string>.Empty);

    /// <summary>
    /// Represents date information for the OPML document.
    /// </summary>
    public sealed record Dates(
        DateTimeOffset? Created,
        DateTimeOffset? Modified)
    {
        /// <summary>
        /// Empty dates instance.
        /// </summary>
        public static Dates Empty { get; } = new(null, null);
    }

    /// <summary>
    /// Represents owner information for the OPML document.
    /// </summary>
    public sealed record Owner(
        string? Name,
        string? Email,
        string? Id)
    {
        /// <summary>
        /// Empty owner instance.
        /// </summary>
        public static Owner Empty { get; } = new(null, null, null);
    }

    /// <summary>
    /// Represents window state information for the OPML document.
    /// </summary>
    public sealed record Window(
        int? Top,
        int? Left,
        int? Bottom,
        int? Right,
        int? VertScrollState)
    {
        /// <summary>
        /// Empty window state instance.
        /// </summary>
        public static Window Empty { get; } = new(null, null, null, null, null);
    }
}
