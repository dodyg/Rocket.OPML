namespace Rocket.OPML;

/// <summary>
/// Represents an OPML 2.0 document.
/// </summary>
public sealed record OpmlDocument(Head Head, Body Body)
{
    /// <summary>
    /// The OPML version (always 2.0).
    /// </summary>
    public const string Version = "2.0";

    /// <summary>
    /// Creates an empty OPML document.
    /// </summary>
    public static OpmlDocument Empty { get; } = new(Head.Empty, Body.Empty);

    /// <summary>
    /// Parses an OPML document from a stream.
    /// </summary>
    /// <param name="stream">The stream containing the OPML document.</param>
    /// <param name="options">Parser options.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A parse result containing the document and any diagnostics.</returns>
    public static Task<ParseResult<OpmlDocument>> ParseAsync(
        Stream stream,
        OpmlParserOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        return OpmlParser.ParseAsync(stream, options ?? OpmlParserOptions.Default, cancellationToken);
    }

    /// <summary>
    /// Gets only the head section from an OPML stream (for large files).
    /// </summary>
    /// <param name="stream">The stream containing the OPML document.</param>
    /// <param name="options">Parser options.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The head section of the document.</returns>
    public static Task<Head> GetHeadAsync(
        Stream stream,
        OpmlParserOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        return OpmlParser.GetHeadAsync(stream, options ?? OpmlParserOptions.Default, cancellationToken);
    }

    /// <summary>
    /// Streams outlines from an OPML document for large files.
    /// </summary>
    /// <param name="stream">The stream containing the OPML document.</param>
    /// <param name="options">Parser options.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>An async enumerable of outline nodes.</returns>
    public static IAsyncEnumerable<OutlineNode> StreamOutlinesAsync(
        Stream stream,
        OpmlParserOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        return OpmlParser.StreamOutlinesAsync(stream, options ?? OpmlParserOptions.Default, cancellationToken);
    }

    /// <summary>
    /// Saves the document to a stream.
    /// </summary>
    /// <param name="stream">The stream to write to.</param>
    /// <param name="validate">Whether to validate before saving.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public Task SaveAsync(
        Stream stream,
        bool validate = false,
        CancellationToken cancellationToken = default)
    {
        return OpmlSerializer.SaveAsync(this, stream, validate, cancellationToken);
    }

    /// <summary>
    /// Validates the document.
    /// </summary>
    /// <returns>Validation result containing any errors or warnings.</returns>
    public ValidationResult Validate()
    {
        return OpmlValidator.Validate(this);
    }

    /// <summary>
    /// Updates outlines matching the predicate with the specified updaters.
    /// </summary>
    /// <param name="predicate">Predicate to select outlines to update.</param>
    /// <param name="updaters">Functions to apply to matching outlines.</param>
    /// <returns>A new document with updated outlines.</returns>
    public OpmlDocument WithUpdatedOutlines(Func<Outline, bool> predicate, params Func<Outline, Outline>[] updaters)
    {
        return this with { Body = Body.WithUpdatedOutlines(predicate, updaters) };
    }
}
