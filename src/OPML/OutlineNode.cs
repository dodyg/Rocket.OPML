namespace Rocket.OPML;

/// <summary>
/// Represents an outline with streaming metadata (depth and parent path).
/// Used in <see cref="OpmlDocument.StreamOutlinesAsync"/>.
/// </summary>
public sealed record OutlineNode(
    Outline Outline,
    int Depth,
    string ParentPath)
{
    /// <summary>
    /// Gets a value indicating whether this is a root-level outline.
    /// </summary>
    public bool IsRoot => Depth == 0;
}
