using System.Collections.Immutable;

namespace Rocket.OPML;

/// <summary>
/// Provides diff functionality for OPML documents.
/// </summary>
public static class OpmlDiff
{
    /// <summary>
    /// Compares two OPML bodies and returns the differences.
    /// </summary>
    /// <param name="left">The left (original) body.</param>
    /// <param name="right">The right (modified) body.</param>
    /// <returns>A diff result containing all changes.</returns>
    public static DiffResult Diff(Body left, Body right)
    {
        var changes = ImmutableList<DiffChange>.Empty.ToBuilder();
        DiffOutlines(left.Outlines, right.Outlines, "body", changes);
        return new DiffResult(changes.ToImmutable());
    }

    private static void DiffOutlines(
        ImmutableList<Outline> left,
        ImmutableList<Outline> right,
        string parentPath,
        ImmutableList<DiffChange>.Builder changes)
    {
        // Build lookup by text for matching
        var leftByText = left
            .Select((o, i) => (Outline: o, Index: i))
            .GroupBy(x => x.Outline.Text)
            .ToDictionary(g => g.Key, g => g.ToList());

        var rightByText = right
            .Select((o, i) => (Outline: o, Index: i))
            .GroupBy(x => x.Outline.Text)
            .ToDictionary(g => g.Key, g => g.ToList());

        var matchedLeft = new HashSet<int>();
        var matchedRight = new HashSet<int>();

        // Find matches and modifications
        foreach (var (text, leftItems) in leftByText)
        {
            if (!rightByText.TryGetValue(text, out var rightItems))
            {
                // All items with this text were removed
                foreach (var (outline, index) in leftItems)
                {
                    changes.Add(new DiffChange(
                        DiffChangeType.Removed,
                        $"{parentPath}/outline[{index}]",
                        outline,
                        null));
                    matchedLeft.Add(index);
                }
                continue;
            }

            // Match items by position within same-text groups
            var minCount = Math.Min(leftItems.Count, rightItems.Count);
            for (var i = 0; i < minCount; i++)
            {
                var (leftOutline, leftIndex) = leftItems[i];
                var (rightOutline, rightIndex) = rightItems[i];

                matchedLeft.Add(leftIndex);
                matchedRight.Add(rightIndex);

                var path = $"{parentPath}/outline[{leftIndex}]";

                // Check if outline content changed (excluding children)
                if (!AreOutlinesEqual(leftOutline, rightOutline))
                {
                    changes.Add(new DiffChange(
                        DiffChangeType.Modified,
                        path,
                        leftOutline,
                        rightOutline));
                }

                // Recursively diff children
                DiffOutlines(leftOutline.Children, rightOutline.Children, path, changes);
            }

            // Handle extra items in left (removed)
            for (var i = minCount; i < leftItems.Count; i++)
            {
                var (outline, index) = leftItems[i];
                changes.Add(new DiffChange(
                    DiffChangeType.Removed,
                    $"{parentPath}/outline[{index}]",
                    outline,
                    null));
                matchedLeft.Add(index);
            }

            // Handle extra items in right (added)
            for (var i = minCount; i < rightItems.Count; i++)
            {
                var (outline, index) = rightItems[i];
                changes.Add(new DiffChange(
                    DiffChangeType.Added,
                    $"{parentPath}/outline[{index}]",
                    null,
                    outline));
                matchedRight.Add(index);
            }
        }

        // Find items in right that have no match in left (added)
        foreach (var (text, rightItems) in rightByText)
        {
            if (leftByText.ContainsKey(text))
            {
                continue;
            }

            foreach (var (outline, index) in rightItems)
            {
                if (!matchedRight.Contains(index))
                {
                    changes.Add(new DiffChange(
                        DiffChangeType.Added,
                        $"{parentPath}/outline[{index}]",
                        null,
                        outline));
                }
            }
        }
    }

    private static bool AreOutlinesEqual(Outline left, Outline right)
    {
        // Compare all properties except children (children are compared recursively)
        return left.Text == right.Text
            && left.Type == right.Type
            && left.IsComment == right.IsComment
            && left.IsBreakpoint == right.IsBreakpoint
            && left.Created == right.Created
            && left.Description == right.Description
            && left.Language == right.Language
            && left.Title == right.Title
            && left.Version == right.Version
            && UrlsEqual(left.XmlUrl, right.XmlUrl)
            && UrlsEqual(left.HtmlUrl, right.HtmlUrl)
            && UrlsEqual(left.Url, right.Url)
            && CategoriesEqual(left.Categories, right.Categories)
            && CustomAttributesEqual(left.CustomAttributes, right.CustomAttributes);
    }

    private static bool UrlsEqual(OpmlUrl? left, OpmlUrl? right)
    {
        if (left is null && right is null) return true;
        if (left is null || right is null) return false;
        return left.Original == right.Original;
    }

    private static bool CategoriesEqual(ImmutableList<Category> left, ImmutableList<Category> right)
    {
        if (left.Count != right.Count) return false;
        for (var i = 0; i < left.Count; i++)
        {
            if (left[i].Path != right[i].Path) return false;
        }
        return true;
    }

    private static bool CustomAttributesEqual(
        ImmutableDictionary<string, string> left,
        ImmutableDictionary<string, string> right)
    {
        if (left.Count != right.Count) return false;
        foreach (var (key, value) in left)
        {
            if (!right.TryGetValue(key, out var rightValue) || value != rightValue)
            {
                return false;
            }
        }
        return true;
    }
}
