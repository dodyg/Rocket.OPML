using System.Collections.Immutable;

namespace Rocket.OPML;

/// <summary>
/// Represents the body section of an OPML document containing outlines.
/// </summary>
public sealed record Body(ImmutableList<Outline> Outlines)
{
    /// <summary>
    /// Creates an empty body with no outlines.
    /// </summary>
    public static Body Empty { get; } = new(ImmutableList<Outline>.Empty);

    /// <summary>
    /// Updates outlines matching the predicate with the specified updaters.
    /// </summary>
    /// <param name="predicate">Predicate to select outlines to update.</param>
    /// <param name="updaters">Functions to apply to matching outlines.</param>
    /// <returns>A new Body with updated outlines.</returns>
    public Body WithUpdatedOutlines(Func<Outline, bool> predicate, params Func<Outline, Outline>[] updaters)
    {
        return new Body(UpdateOutlinesRecursive(Outlines, predicate, updaters));
    }

    private static ImmutableList<Outline> UpdateOutlinesRecursive(
        ImmutableList<Outline> outlines,
        Func<Outline, bool> predicate,
        Func<Outline, Outline>[] updaters)
    {
        var builder = outlines.ToBuilder();
        for (var i = 0; i < builder.Count; i++)
        {
            var outline = builder[i];
            var updated = outline;

            if (predicate(outline))
            {
                foreach (var updater in updaters)
                {
                    updated = updater(updated);
                }
            }

            if (outline.Children.Count > 0)
            {
                var updatedChildren = UpdateOutlinesRecursive(outline.Children, predicate, updaters);
                if (!ReferenceEquals(updatedChildren, outline.Children))
                {
                    updated = updated with { Children = updatedChildren };
                }
            }

            builder[i] = updated;
        }

        return builder.ToImmutable();
    }
}
