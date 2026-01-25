namespace Rocket.OPML;

/// <summary>
/// Represents a hierarchical category path (e.g., "/business/finance").
/// </summary>
public sealed record Category
{
    /// <summary>
    /// Gets the normalized path (with leading slash, no trailing slash).
    /// </summary>
    public string Path { get; }

    /// <summary>
    /// Gets the original path string as it appeared in the document.
    /// </summary>
    public string Original { get; }

    /// <summary>
    /// Gets the path segments.
    /// </summary>
    public IReadOnlyList<string> Segments { get; }

    private Category(string original, string normalizedPath, IReadOnlyList<string> segments)
    {
        Original = original;
        Path = normalizedPath;
        Segments = segments;
    }

    /// <summary>
    /// Parses a category from a string.
    /// </summary>
    /// <param name="path">The category path string.</param>
    /// <returns>A Category instance.</returns>
    public static Category Parse(string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        var original = path;

        // Normalize: ensure leading slash, remove trailing slash
        var normalized = path.Trim();
        if (!normalized.StartsWith('/'))
        {
            normalized = "/" + normalized;
        }
        if (normalized.Length > 1 && normalized.EndsWith('/'))
        {
            normalized = normalized[..^1];
        }

        // Parse segments (skip empty entries from leading slash)
        var segments = normalized
            .Split('/', StringSplitOptions.RemoveEmptyEntries)
            .ToArray();

        return new Category(original, normalized, segments);
    }

    /// <summary>
    /// Parses multiple categories from a comma-separated string.
    /// </summary>
    /// <param name="categoriesString">Comma-separated category paths.</param>
    /// <returns>List of Category instances.</returns>
    public static IReadOnlyList<Category> ParseMultiple(string categoriesString)
    {
        if (string.IsNullOrWhiteSpace(categoriesString))
        {
            return [];
        }

        return categoriesString
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(Parse)
            .ToArray();
    }

    /// <summary>
    /// Checks if this category is under the specified parent path.
    /// Case-sensitive matching.
    /// </summary>
    /// <param name="parentPath">The parent path to check.</param>
    /// <returns>True if this category is under the parent path.</returns>
    public bool IsUnder(string parentPath)
    {
        var parent = Parse(parentPath);

        if (parent.Segments.Count > Segments.Count)
        {
            return false;
        }

        for (var i = 0; i < parent.Segments.Count; i++)
        {
            if (!string.Equals(Segments[i], parent.Segments[i], StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Returns the normalized path string.
    /// </summary>
    public override string ToString() => Path;

    /// <summary>
    /// Implicit conversion from string.
    /// </summary>
    public static implicit operator Category(string path) => Parse(path);
}
