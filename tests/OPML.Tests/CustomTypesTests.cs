using Rocket.OPML;

namespace OPML.Tests;

public class CategoryTests
{
    [Test]
    public async Task Parse_WithLeadingSlash_NormalizesPath()
    {
        var category = Category.Parse("/tech/programming");

        await Assert.That(category.Path).IsEqualTo("/tech/programming");
    }

    [Test]
    public async Task Parse_WithoutLeadingSlash_AddsSlash()
    {
        var category = Category.Parse("tech/programming");

        await Assert.That(category.Path).IsEqualTo("/tech/programming");
    }

    [Test]
    public async Task Parse_WithTrailingSlash_RemovesSlash()
    {
        var category = Category.Parse("/tech/programming/");

        await Assert.That(category.Path).IsEqualTo("/tech/programming");
    }

    [Test]
    public async Task Segments_ParsesCorrectly()
    {
        var category = Category.Parse("/tech/programming/csharp");

        await Assert.That(category.Segments).HasCount().EqualTo(3);
        await Assert.That(category.Segments[0]).IsEqualTo("tech");
        await Assert.That(category.Segments[1]).IsEqualTo("programming");
        await Assert.That(category.Segments[2]).IsEqualTo("csharp");
    }

    [Test]
    public async Task IsUnder_ParentPath_ReturnsTrue()
    {
        var category = Category.Parse("/tech/programming/csharp");

        await Assert.That(category.IsUnder("/tech")).IsTrue();
        await Assert.That(category.IsUnder("/tech/programming")).IsTrue();
    }

    [Test]
    public async Task IsUnder_NonParentPath_ReturnsFalse()
    {
        var category = Category.Parse("/tech/programming");

        await Assert.That(category.IsUnder("/news")).IsFalse();
        await Assert.That(category.IsUnder("/tech/hardware")).IsFalse();
    }

    [Test]
    public async Task IsUnder_SamePath_ReturnsTrue()
    {
        var category = Category.Parse("/tech/programming");

        await Assert.That(category.IsUnder("/tech/programming")).IsTrue();
    }

    [Test]
    public async Task IsUnder_CaseSensitive()
    {
        var category = Category.Parse("/Tech/Programming");

        await Assert.That(category.IsUnder("/tech")).IsFalse();
        await Assert.That(category.IsUnder("/Tech")).IsTrue();
    }

    [Test]
    public async Task ParseMultiple_CommaSeparated_ParsesAll()
    {
        var categories = Category.ParseMultiple("/tech,/news,/sports");

        await Assert.That(categories).HasCount().EqualTo(3);
        await Assert.That(categories[0].Path).IsEqualTo("/tech");
        await Assert.That(categories[1].Path).IsEqualTo("/news");
        await Assert.That(categories[2].Path).IsEqualTo("/sports");
    }

    [Test]
    public async Task Original_PreservesOriginalString()
    {
        var category = Category.Parse("tech/programming/");

        await Assert.That(category.Original).IsEqualTo("tech/programming/");
        await Assert.That(category.Path).IsEqualTo("/tech/programming");
    }
}

public class OpmlUrlTests
{
    [Test]
    public async Task Parse_ValidAbsoluteUrl_ParsesSuccessfully()
    {
        var url = OpmlUrl.Parse("https://example.com/feed.xml");

        await Assert.That(url.IsValid).IsTrue();
        await Assert.That(url.Parsed).IsNotNull();
        await Assert.That(url.Parsed!.Host).IsEqualTo("example.com");
    }

    [Test]
    public async Task Parse_RelativeUrl_ParsesSuccessfully()
    {
        var url = OpmlUrl.Parse("/feeds/main.xml");

        await Assert.That(url.IsValid).IsTrue();
        await Assert.That(url.IsRelative).IsTrue();
    }

    [Test]
    public async Task Parse_InvalidUrl_StoresOriginal()
    {
        // Note: The Uri class is very lenient and will parse almost anything as a relative URL.
        // Only URLs with null characters or specific malformed patterns fail parsing.
        // For this test, we use an empty/whitespace string which we treat as invalid.
        var url = OpmlUrl.Parse("   ");

        await Assert.That(url.IsValid).IsFalse();
        await Assert.That(url.Parsed).IsNull();
        await Assert.That(url.Original).IsEqualTo("   ");
    }

    [Test]
    public async Task Resolve_RelativeAgainstBase_ReturnsAbsolute()
    {
        var url = OpmlUrl.Parse("/feeds/main.xml");
        var baseUrl = new Uri("https://example.com/opml/");

        var resolved = url.Resolve(baseUrl);

        await Assert.That(resolved).IsNotNull();
        await Assert.That(resolved!.AbsoluteUri).IsEqualTo("https://example.com/feeds/main.xml");
    }

    [Test]
    public async Task Resolve_AbsoluteUrl_ReturnsSameUrl()
    {
        var url = OpmlUrl.Parse("https://other.com/feed.xml");
        var baseUrl = new Uri("https://example.com/");

        var resolved = url.Resolve(baseUrl);

        await Assert.That(resolved!.AbsoluteUri).IsEqualTo("https://other.com/feed.xml");
    }

    [Test]
    public async Task ToString_ReturnsOriginal()
    {
        var url = OpmlUrl.Parse("https://example.com/feed.xml");

        await Assert.That(url.ToString()).IsEqualTo("https://example.com/feed.xml");
    }

    [Test]
    public async Task ImplicitConversion_FromString_Works()
    {
        OpmlUrl url = "https://example.com/feed.xml";

        await Assert.That(url.IsValid).IsTrue();
    }
}
