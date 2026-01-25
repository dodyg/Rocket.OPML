using System.Collections.Immutable;

namespace Rocket.OPML;

/// <summary>
/// Result of comparing two OPML body trees.
/// </summary>
public sealed record DiffResult(ImmutableList<DiffChange> Changes)
{
    /// <summary>
    /// Gets a value indicating whether there are any differences.
    /// </summary>
    public bool HasChanges => Changes.Count > 0;

    /// <summary>
    /// Gets only the added outlines.
    /// </summary>
    public IEnumerable<DiffChange> Added => Changes.Where(c => c.Type == DiffChangeType.Added);

    /// <summary>
    /// Gets only the removed outlines.
    /// </summary>
    public IEnumerable<DiffChange> Removed => Changes.Where(c => c.Type == DiffChangeType.Removed);

    /// <summary>
    /// Gets only the modified outlines.
    /// </summary>
    public IEnumerable<DiffChange> Modified => Changes.Where(c => c.Type == DiffChangeType.Modified);

    /// <summary>
    /// An empty diff result with no changes.
    /// </summary>
    public static DiffResult Empty { get; } = new(ImmutableList<DiffChange>.Empty);
}

/// <summary>
/// Represents a single change in the diff.
/// </summary>
public sealed record DiffChange(
    DiffChangeType Type,
    string Path,
    Outline? Left,
    Outline? Right);

/// <summary>
/// Type of change in a diff.
/// </summary>
public enum DiffChangeType
{
    /// <summary>
    /// Outline was added in the right document.
    /// </summary>
    Added,

    /// <summary>
    /// Outline was removed from the left document.
    /// </summary>
    Removed,

    /// <summary>
    /// Outline was modified between documents.
    /// </summary>
    Modified
}
