using System.Text;
using Rocket.OPML;

namespace OPML.Tests;

public class ParsingTests
{
    [Test]
    public async Task ParseAsync_Iso88591Declaration_TranscodesToUtf8()
    {
        const string xml = """
            <?xml version="1.0" encoding="ISO-8859-1"?>
            <opml version="2.0">
              <head><title>Example</title></head>
              <body><outline text="Café" url="https://example.org/post.md"/></body>
            </opml>
            """;

        using var stream = new MemoryStream(Encoding.Latin1.GetBytes(xml));
        var result = await OpmlDocument.ParseAsync(stream);

        await Assert.That(result.IsSuccess).IsTrue();
        await Assert.That(result.Document!.Body.Outlines[0].Text).IsEqualTo("Café");
    }

    [Test]
    public async Task ParseAsync_UnsupportedEncoding_ReturnsDiagnostic()
    {
        const string xml = """<?xml version="1.0" encoding="x-bogus"?><opml version="2.0"><body/></opml>""";

        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(xml));
        var result = await OpmlDocument.ParseAsync(stream);

        await Assert.That(result.IsSuccess).IsFalse();
        await Assert.That(result.Errors.First().Code).IsEqualTo(ParseErrorCode.UnsupportedEncoding);
    }

    [Test]
    public async Task ParseAsync_BasicDocument_ReturnsSuccessResult()
    {
        var opml = """
            <?xml version="1.0" encoding="UTF-8"?>
            <opml version="2.0">
              <head>
                <title>Test Document</title>
              </head>
              <body>
                <outline text="Item 1"/>
                <outline text="Item 2"/>
              </body>
            </opml>
            """;

        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(opml));
        var result = await OpmlDocument.ParseAsync(stream);

        await Assert.That(result.IsSuccess).IsTrue();
        await Assert.That(result.Document).IsNotNull();
        await Assert.That(result.Document!.Head.Title).IsEqualTo("Test Document");
        await Assert.That(result.Document.Body.Outlines).HasCount().EqualTo(2);
    }

    [Test]
    public async Task ParseAsync_NestedOutlines_ParsesHierarchy()
    {
        var opml = """
            <?xml version="1.0" encoding="UTF-8"?>
            <opml version="2.0">
              <head/>
              <body>
                <outline text="Parent">
                  <outline text="Child 1"/>
                  <outline text="Child 2">
                    <outline text="Grandchild"/>
                  </outline>
                </outline>
              </body>
            </opml>
            """;

        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(opml));
        var result = await OpmlDocument.ParseAsync(stream);

        await Assert.That(result.IsSuccess).IsTrue();
        var parent = result.Document!.Body.Outlines[0];
        await Assert.That(parent.Text).IsEqualTo("Parent");
        await Assert.That(parent.Children).HasCount().EqualTo(2);
        await Assert.That(parent.Children[1].Children[0].Text).IsEqualTo("Grandchild");
    }

    [Test]
    public async Task ParseAsync_RssOutline_ParsesAllAttributes()
    {
        var opml = """
            <?xml version="1.0" encoding="UTF-8"?>
            <opml version="2.0">
              <head/>
              <body>
                <outline text="My Feed" type="rss"
                         xmlUrl="https://example.com/feed.xml"
                         htmlUrl="https://example.com"
                         description="A test feed"
                         language="en-US"/>
              </body>
            </opml>
            """;

        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(opml));
        var result = await OpmlDocument.ParseAsync(stream);

        await Assert.That(result.IsSuccess).IsTrue();
        var outline = result.Document!.Body.Outlines[0];
        await Assert.That(outline.Type).IsEqualTo("rss");
        await Assert.That(outline.XmlUrl?.Original).IsEqualTo("https://example.com/feed.xml");
        await Assert.That(outline.HtmlUrl?.Original).IsEqualTo("https://example.com");
        await Assert.That(outline.Description).IsEqualTo("A test feed");
        await Assert.That(outline.Language).IsEqualTo("en-US");
    }

    [Test]
    public async Task ParseAsync_HeadElements_ParsesAllFields()
    {
        var opml = """
            <?xml version="1.0" encoding="UTF-8"?>
            <opml version="2.0">
              <head>
                <title>My Subscriptions</title>
                <dateCreated>Mon, 01 Jan 2024 12:00:00 GMT</dateCreated>
                <dateModified>Tue, 02 Jan 2024 12:00:00 GMT</dateModified>
                <ownerName>John Doe</ownerName>
                <ownerEmail>john@example.com</ownerEmail>
                <ownerId>https://example.com/john</ownerId>
                <docs>http://opml.org/spec2.opml</docs>
              </head>
              <body>
                <outline text="Test"/>
              </body>
            </opml>
            """;

        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(opml));
        var result = await OpmlDocument.ParseAsync(stream);

        await Assert.That(result.IsSuccess).IsTrue();
        var head = result.Document!.Head;
        await Assert.That(head.Title).IsEqualTo("My Subscriptions");
        await Assert.That(head.OwnerInfo.Name).IsEqualTo("John Doe");
        await Assert.That(head.OwnerInfo.Email).IsEqualTo("john@example.com");
        await Assert.That(head.OwnerInfo.Id).IsEqualTo("https://example.com/john");
        await Assert.That(head.Docs).IsEqualTo("http://opml.org/spec2.opml");
        await Assert.That(head.DateInfo.Created).IsNotNull();
        await Assert.That(head.DateInfo.Modified).IsNotNull();
    }

    [Test]
    public async Task ParseAsync_CustomAttributes_PreservesForRoundTripping()
    {
        var opml = """
            <?xml version="1.0" encoding="UTF-8"?>
            <opml version="2.0">
              <head/>
              <body>
                <outline text="Test" customAttr="custom value" anotherAttr="123"/>
              </body>
            </opml>
            """;

        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(opml));
        var result = await OpmlDocument.ParseAsync(stream);

        await Assert.That(result.IsSuccess).IsTrue();
        var outline = result.Document!.Body.Outlines[0];
        await Assert.That(outline.CustomAttributes["customAttr"]).IsEqualTo("custom value");
        await Assert.That(outline.CustomAttributes["anotherAttr"]).IsEqualTo("123");
    }

    [Test]
    public async Task ParseAsync_MissingBody_ReturnsFailure()
    {
        var opml = """
            <?xml version="1.0" encoding="UTF-8"?>
            <opml version="2.0">
              <head>
                <title>No Body</title>
              </head>
            </opml>
            """;

        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(opml));
        var result = await OpmlDocument.ParseAsync(stream);

        await Assert.That(result.IsSuccess).IsFalse();
        await Assert.That(result.Errors.Any(e => e.Code == ParseErrorCode.MissingBody)).IsTrue();
    }

    [Test]
    public async Task ParseAsync_MalformedDate_ReturnsWarning()
    {
        var opml = """
            <?xml version="1.0" encoding="UTF-8"?>
            <opml version="2.0">
              <head>
                <dateCreated>not a date</dateCreated>
              </head>
              <body>
                <outline text="Test"/>
              </body>
            </opml>
            """;

        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(opml));
        var result = await OpmlDocument.ParseAsync(stream);

        await Assert.That(result.IsSuccess).IsTrue();
        await Assert.That(result.Warnings.Any(w => w.Code == ParseErrorCode.MalformedDate)).IsTrue();
        await Assert.That(result.Document!.Head.DateInfo.Created).IsNull();
    }

    [Test]
    public async Task ParseAsync_HtmlEncodedText_DecodesCorrectly()
    {
        var opml = """
            <?xml version="1.0" encoding="UTF-8"?>
            <opml version="2.0">
              <head/>
              <body>
                <outline text="Tom &amp; Jerry"/>
              </body>
            </opml>
            """;

        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(opml));
        var result = await OpmlDocument.ParseAsync(stream);

        await Assert.That(result.IsSuccess).IsTrue();
        // Note: the XML reader automatically decodes XML entities
        await Assert.That(result.Document!.Body.Outlines[0].Text).IsEqualTo("Tom & Jerry");
        await Assert.That(result.Document!.Body.Outlines[0].TextRaw).IsEqualTo("Tom & Jerry");
    }

    [Test]
    public async Task ParseAsync_Categories_ParsesCorrectly()
    {
        var opml = """
            <?xml version="1.0" encoding="UTF-8"?>
            <opml version="2.0">
              <head/>
              <body>
                <outline text="Test" category="/tech/programming,/news"/>
              </body>
            </opml>
            """;

        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(opml));
        var result = await OpmlDocument.ParseAsync(stream);

        await Assert.That(result.IsSuccess).IsTrue();
        var outline = result.Document!.Body.Outlines[0];
        await Assert.That(outline.Categories).HasCount().EqualTo(2);
        await Assert.That(outline.Categories[0].Path).IsEqualTo("/tech/programming");
        await Assert.That(outline.Categories[1].Path).IsEqualTo("/news");
    }
}
