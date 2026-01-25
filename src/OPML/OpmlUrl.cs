namespace Rocket.OPML;

/// <summary>
/// Represents a URL in an OPML document with lenient parsing.
/// Stores the original string and parsed Uri (if valid).
/// </summary>
public sealed record OpmlUrl
{
    /// <summary>
    /// Gets the original URL string as it appeared in the document.
    /// </summary>
    public string Original { get; }

    /// <summary>
    /// Gets the parsed Uri, or null if the URL is malformed.
    /// </summary>
    public Uri? Parsed { get; }

    /// <summary>
    /// Gets a value indicating whether the URL is valid.
    /// </summary>
    public bool IsValid => Parsed is not null;

    /// <summary>
    /// Gets a value indicating whether this is a relative URL.
    /// </summary>
    public bool IsRelative => Parsed?.IsAbsoluteUri == false;

    private OpmlUrl(string original, Uri? parsed)
    {
        Original = original;
        Parsed = parsed;
    }

    /// <summary>
    /// Creates an OpmlUrl from a string, with lenient parsing.
    /// </summary>
    /// <param name="url">The URL string.</param>
    /// <returns>An OpmlUrl instance.</returns>
    public static OpmlUrl Parse(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return new OpmlUrl(url, null);
        }

        // Check if it looks like a relative URL (starts with /, ./, ../, or has no scheme)
        if (url.StartsWith('/') || url.StartsWith("./", StringComparison.Ordinal) || url.StartsWith("../", StringComparison.Ordinal))
        {
            if (Uri.TryCreate(url, UriKind.Relative, out var relativeUri))
            {
                return new OpmlUrl(url, relativeUri);
            }
        }

        // Try absolute URI first (has a scheme like http://, https://, file://, etc.)
        if (Uri.TryCreate(url, UriKind.Absolute, out var absoluteUri))
        {
            return new OpmlUrl(url, absoluteUri);
        }

        // Try relative URI
        if (Uri.TryCreate(url, UriKind.Relative, out var relativeUri2))
        {
            return new OpmlUrl(url, relativeUri2);
        }

        // Invalid URL, store original for round-tripping
        return new OpmlUrl(url, null);
    }

    /// <summary>
    /// Resolves a relative URL against a base URL.
    /// </summary>
    /// <param name="baseUrl">The base URL to resolve against.</param>
    /// <returns>The resolved absolute URI, or null if resolution fails.</returns>
    public Uri? Resolve(Uri? baseUrl)
    {
        if (Parsed is null)
        {
            return null;
        }

        if (Parsed.IsAbsoluteUri)
        {
            return Parsed;
        }

        if (baseUrl is null)
        {
            return null;
        }

        return new Uri(baseUrl, Parsed);
    }

    /// <summary>
    /// Returns the original URL string.
    /// </summary>
    public override string ToString() => Original;

    /// <summary>
    /// Implicit conversion from string.
    /// </summary>
    public static implicit operator OpmlUrl(string url) => Parse(url);
}
