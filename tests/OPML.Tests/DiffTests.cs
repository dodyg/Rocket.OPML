using System.Collections.Immutable;
using Rocket.OPML;

namespace OPML.Tests;

public class DiffTests
{
    [Test]
    public async Task Diff_IdenticalBodies_NoChanges()
    {
        var body = new Body([
            Outline.Create("Item 1"),
            Outline.Create("Item 2")
        ]);

        var result = OpmlDiff.Diff(body, body);

        await Assert.That(result.HasChanges).IsFalse();
    }

    [Test]
    public async Task Diff_AddedOutline_DetectsAddition()
    {
        var left = new Body([
            Outline.Create("Item 1")
        ]);

        var right = new Body([
            Outline.Create("Item 1"),
            Outline.Create("Item 2")
        ]);

        var result = OpmlDiff.Diff(left, right);

        await Assert.That(result.HasChanges).IsTrue();
        await Assert.That(result.Added.Count()).IsEqualTo(1);
        await Assert.That(result.Added.First().Right!.Text).IsEqualTo("Item 2");
    }

    [Test]
    public async Task Diff_RemovedOutline_DetectsRemoval()
    {
        var left = new Body([
            Outline.Create("Item 1"),
            Outline.Create("Item 2")
        ]);

        var right = new Body([
            Outline.Create("Item 1")
        ]);

        var result = OpmlDiff.Diff(left, right);

        await Assert.That(result.HasChanges).IsTrue();
        await Assert.That(result.Removed.Count()).IsEqualTo(1);
        await Assert.That(result.Removed.First().Left!.Text).IsEqualTo("Item 2");
    }

    [Test]
    public async Task Diff_ModifiedOutline_DetectsModification()
    {
        var left = new Body([
            new Outline { Text = "Item", Description = "Old description" }
        ]);

        var right = new Body([
            new Outline { Text = "Item", Description = "New description" }
        ]);

        var result = OpmlDiff.Diff(left, right);

        await Assert.That(result.HasChanges).IsTrue();
        await Assert.That(result.Modified.Count()).IsEqualTo(1);
        await Assert.That(result.Modified.First().Left!.Description).IsEqualTo("Old description");
        await Assert.That(result.Modified.First().Right!.Description).IsEqualTo("New description");
    }

    [Test]
    public async Task Diff_NestedChanges_DetectsAtCorrectPath()
    {
        var left = new Body([
            new Outline
            {
                Text = "Parent",
                Children = [Outline.Create("Child 1")]
            }
        ]);

        var right = new Body([
            new Outline
            {
                Text = "Parent",
                Children = [
                    Outline.Create("Child 1"),
                    Outline.Create("Child 2")
                ]
            }
        ]);

        var result = OpmlDiff.Diff(left, right);

        await Assert.That(result.HasChanges).IsTrue();
        await Assert.That(result.Added.Count()).IsEqualTo(1);
        await Assert.That(result.Added.First().Path).StartsWith("body/outline[0]");
    }

    [Test]
    public async Task Diff_MultipleChanges_DetectsAll()
    {
        var left = new Body([
            Outline.Create("Keep"),
            Outline.Create("Remove"),
            new Outline { Text = "Modify", Description = "Before" }
        ]);

        var right = new Body([
            Outline.Create("Keep"),
            new Outline { Text = "Modify", Description = "After" },
            Outline.Create("Add")
        ]);

        var result = OpmlDiff.Diff(left, right);

        await Assert.That(result.Added.Count()).IsEqualTo(1);
        await Assert.That(result.Removed.Count()).IsEqualTo(1);
        await Assert.That(result.Modified.Count()).IsEqualTo(1);
    }

    [Test]
    public async Task Diff_DifferentCustomAttributes_DetectsModification()
    {
        var left = new Body([
            new Outline
            {
                Text = "Item",
                CustomAttributes = ImmutableDictionary<string, string>.Empty.Add("key", "value1")
            }
        ]);

        var right = new Body([
            new Outline
            {
                Text = "Item",
                CustomAttributes = ImmutableDictionary<string, string>.Empty.Add("key", "value2")
            }
        ]);

        var result = OpmlDiff.Diff(left, right);

        await Assert.That(result.Modified.Count()).IsEqualTo(1);
    }
}
