using System.Collections.Immutable;
using Rocket.OPML;

namespace OPML.Tests;

public class ValidationTests
{
    [Test]
    public async Task Validate_ValidDocument_ReturnsValid()
    {
        var doc = new OpmlDocument(
            Head.Empty,
            new Body([
                Outline.Create("Valid outline")
            ]));

        var result = doc.Validate();

        await Assert.That(result.IsValid).IsTrue();
        await Assert.That(result.Diagnostics).IsEmpty();
    }

    [Test]
    public async Task Validate_RssWithoutXmlUrl_ReturnsError()
    {
        var doc = new OpmlDocument(
            Head.Empty,
            new Body([
                new Outline { Text = "Missing xmlUrl", Type = "rss" }
            ]));

        var result = doc.Validate();

        await Assert.That(result.IsValid).IsFalse();
        await Assert.That(result.Errors.Any(e => e.Code == ValidationErrorCode.RssOutlineMissingXmlUrl)).IsTrue();
    }

    [Test]
    public async Task Validate_IncludeWithoutUrl_ReturnsError()
    {
        var doc = new OpmlDocument(
            Head.Empty,
            new Body([
                new Outline { Text = "Missing url", Type = "include" }
            ]));

        var result = doc.Validate();

        await Assert.That(result.IsValid).IsFalse();
        await Assert.That(result.Errors.Any(e => e.Code == ValidationErrorCode.IncludeOutlineMissingUrl)).IsTrue();
    }

    [Test]
    public async Task Validate_LinkWithoutUrl_ReturnsError()
    {
        var doc = new OpmlDocument(
            Head.Empty,
            new Body([
                new Outline { Text = "Missing url", Type = "link" }
            ]));

        var result = doc.Validate();

        await Assert.That(result.IsValid).IsFalse();
        await Assert.That(result.Errors.Any(e => e.Code == ValidationErrorCode.LinkOutlineMissingUrl)).IsTrue();
    }

    [Test]
    public async Task Validate_InvalidEmail_ReturnsWarning()
    {
        var doc = new OpmlDocument(
            new Head(
                Title: "Test",
                DateInfo: Head.Dates.Empty,
                OwnerInfo: new Head.Owner("John", "not-an-email", null),
                WindowState: Head.Window.Empty,
                Docs: null,
                CustomElements: ImmutableDictionary<string, string>.Empty),
            new Body([Outline.Create("Test")]));

        var result = doc.Validate();

        await Assert.That(result.Warnings.Any(w => w.Code == ValidationErrorCode.InvalidEmail)).IsTrue();
    }

    [Test]
    public async Task Validate_EmptyBody_ReturnsWarning()
    {
        var doc = new OpmlDocument(Head.Empty, Body.Empty);

        var result = doc.Validate();

        await Assert.That(result.Warnings.Any(w => w.Code == ValidationErrorCode.EmptyDocument)).IsTrue();
    }

    [Test]
    public async Task Validate_InvalidXmlUrl_ReturnsWarning()
    {
        // Note: The Uri class is very lenient, so we use an empty/whitespace URL which we treat as invalid
        var doc = new OpmlDocument(
            Head.Empty,
            new Body([
                new Outline
                {
                    Text = "Invalid URL",
                    Type = "rss",
                    XmlUrl = OpmlUrl.Parse("   ")
                }
            ]));

        var result = doc.Validate();

        await Assert.That(result.Warnings.Any(w => w.Code == ValidationErrorCode.InvalidUrl)).IsTrue();
    }

    [Test]
    public async Task Validate_NestedOutlines_ValidatesRecursively()
    {
        var doc = new OpmlDocument(
            Head.Empty,
            new Body([
                new Outline
                {
                    Text = "Parent",
                    Children = [
                        new Outline { Text = "Child", Type = "rss" } // Missing xmlUrl
                    ]
                }
            ]));

        var result = doc.Validate();

        await Assert.That(result.IsValid).IsFalse();
        await Assert.That(result.Errors.First().Path).IsEqualTo("body/outline[0]/outline[0]");
    }
}
