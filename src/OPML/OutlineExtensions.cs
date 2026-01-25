namespace Rocket.OPML;

/// <summary>
/// LINQ-style extension methods for navigating outline trees.
/// </summary>
public static class OutlineExtensions
{
    /// <summary>
    /// Returns all descendant outlines of this outline.
    /// </summary>
    /// <param name="outline">The outline to get descendants from.</param>
    /// <returns>All descendant outlines in depth-first order.</returns>
    public static IEnumerable<Outline> Descendants(this Outline outline)
    {
        foreach (var child in outline.Children)
        {
            yield return child;
            foreach (var descendant in child.Descendants())
            {
                yield return descendant;
            }
        }
    }

    /// <summary>
    /// Returns this outline and all its descendants.
    /// </summary>
    /// <param name="outline">The outline to include with its descendants.</param>
    /// <returns>This outline followed by all descendants in depth-first order.</returns>
    public static IEnumerable<Outline> DescendantsAndSelf(this Outline outline)
    {
        yield return outline;
        foreach (var descendant in outline.Descendants())
        {
            yield return descendant;
        }
    }

    /// <summary>
    /// Returns all outlines in the body and their descendants.
    /// </summary>
    /// <param name="body">The body to get all outlines from.</param>
    /// <returns>All outlines in depth-first order.</returns>
    public static IEnumerable<Outline> AllOutlines(this Body body)
    {
        foreach (var outline in body.Outlines)
        {
            yield return outline;
            foreach (var descendant in outline.Descendants())
            {
                yield return descendant;
            }
        }
    }

    /// <summary>
    /// Returns all outlines in the document and their descendants.
    /// </summary>
    /// <param name="document">The document to get all outlines from.</param>
    /// <returns>All outlines in depth-first order.</returns>
    public static IEnumerable<Outline> AllOutlines(this OpmlDocument document)
    {
        return document.Body.AllOutlines();
    }

    /// <summary>
    /// Finds all outlines matching a predicate.
    /// </summary>
    /// <param name="document">The document to search.</param>
    /// <param name="predicate">The predicate to match.</param>
    /// <returns>All matching outlines.</returns>
    public static IEnumerable<Outline> FindOutlines(this OpmlDocument document, Func<Outline, bool> predicate)
    {
        return document.AllOutlines().Where(predicate);
    }

    /// <summary>
    /// Finds all outlines matching a predicate.
    /// </summary>
    /// <param name="body">The body to search.</param>
    /// <param name="predicate">The predicate to match.</param>
    /// <returns>All matching outlines.</returns>
    public static IEnumerable<Outline> FindOutlines(this Body body, Func<Outline, bool> predicate)
    {
        return body.AllOutlines().Where(predicate);
    }

    /// <summary>
    /// Finds all outlines of a specific type.
    /// </summary>
    /// <param name="document">The document to search.</param>
    /// <param name="type">The type to find (e.g., "rss", "link", "include").</param>
    /// <returns>All outlines of the specified type.</returns>
    public static IEnumerable<Outline> FindByType(this OpmlDocument document, string type)
    {
        return document.FindOutlines(o => string.Equals(o.Type, type, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Finds all outlines of a specific type.
    /// </summary>
    /// <param name="body">The body to search.</param>
    /// <param name="type">The type to find (e.g., "rss", "link", "include").</param>
    /// <returns>All outlines of the specified type.</returns>
    public static IEnumerable<Outline> FindByType(this Body body, string type)
    {
        return body.FindOutlines(o => string.Equals(o.Type, type, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Finds all RSS feed outlines.
    /// </summary>
    /// <param name="document">The document to search.</param>
    /// <returns>All RSS feed outlines.</returns>
    public static IEnumerable<Outline> RssFeeds(this OpmlDocument document)
    {
        return document.FindByType("rss");
    }

    /// <summary>
    /// Finds all RSS feed outlines.
    /// </summary>
    /// <param name="body">The body to search.</param>
    /// <returns>All RSS feed outlines.</returns>
    public static IEnumerable<Outline> RssFeeds(this Body body)
    {
        return body.FindByType("rss");
    }

    /// <summary>
    /// Finds all outlines in a specific category.
    /// </summary>
    /// <param name="document">The document to search.</param>
    /// <param name="categoryPath">The category path to match.</param>
    /// <returns>All outlines in the specified category.</returns>
    public static IEnumerable<Outline> FindByCategory(this OpmlDocument document, string categoryPath)
    {
        return document.FindOutlines(o => o.Categories.Any(c => c.IsUnder(categoryPath)));
    }

    /// <summary>
    /// Calculates the depth of all outlines in the document.
    /// </summary>
    /// <param name="document">The document to analyze.</param>
    /// <returns>Tuples of (outline, depth) for all outlines.</returns>
    public static IEnumerable<(Outline Outline, int Depth)> WithDepth(this OpmlDocument document)
    {
        return document.Body.WithDepth();
    }

    /// <summary>
    /// Calculates the depth of all outlines in the body.
    /// </summary>
    /// <param name="body">The body to analyze.</param>
    /// <returns>Tuples of (outline, depth) for all outlines.</returns>
    public static IEnumerable<(Outline Outline, int Depth)> WithDepth(this Body body)
    {
        foreach (var outline in body.Outlines)
        {
            foreach (var item in WithDepthRecursive(outline, 0))
            {
                yield return item;
            }
        }
    }

    private static IEnumerable<(Outline Outline, int Depth)> WithDepthRecursive(Outline outline, int depth)
    {
        yield return (outline, depth);
        foreach (var child in outline.Children)
        {
            foreach (var item in WithDepthRecursive(child, depth + 1))
            {
                yield return item;
            }
        }
    }
}
