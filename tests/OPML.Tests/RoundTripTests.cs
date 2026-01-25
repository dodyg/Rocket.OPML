using System.Text;
using Rocket.OPML;

namespace OPML.Tests;

public class RoundTripTests
{
    [Test]
    public async Task RoundTrip_BasicDocument_PreservesContent()
    {
        var opml = """
            <?xml version="1.0" encoding="UTF-8"?>
            <opml version="2.0">
              <head>
                <title>Test Document</title>
              </head>
              <body>
                <outline text="Item 1" type="rss" xmlUrl="https://example.com/feed.xml"/>
                <outline text="Item 2">
                  <outline text="Child"/>
                </outline>
              </body>
            </opml>
            """;

        // Parse
        using var inputStream = new MemoryStream(Encoding.UTF8.GetBytes(opml));
        var result1 = await OpmlDocument.ParseAsync(inputStream);
        await Assert.That(result1.IsSuccess).IsTrue();

        // Serialize
        using var outputStream = new MemoryStream();
        await result1.Document!.SaveAsync(outputStream);
        outputStream.Position = 0;

        // Parse again
        var result2 = await OpmlDocument.ParseAsync(outputStream);
        await Assert.That(result2.IsSuccess).IsTrue();

        // Verify equality
        await Assert.That(result2.Document!.Head.Title).IsEqualTo(result1.Document!.Head.Title);
        await Assert.That(result2.Document.Body.Outlines).HasCount().EqualTo(result1.Document.Body.Outlines.Count);
        await Assert.That(result2.Document.Body.Outlines[0].Text).IsEqualTo(result1.Document.Body.Outlines[0].Text);
        await Assert.That(result2.Document.Body.Outlines[0].XmlUrl?.Original).IsEqualTo(result1.Document.Body.Outlines[0].XmlUrl?.Original);
    }

    [Test]
    public async Task RoundTrip_CustomAttributes_Preserved()
    {
        var opml = """
            <?xml version="1.0" encoding="UTF-8"?>
            <opml version="2.0">
              <head/>
              <body>
                <outline text="Test" myCustom="value" anotherOne="123"/>
              </body>
            </opml>
            """;

        // Parse
        using var inputStream = new MemoryStream(Encoding.UTF8.GetBytes(opml));
        var result1 = await OpmlDocument.ParseAsync(inputStream);

        // Serialize
        using var outputStream = new MemoryStream();
        await result1.Document!.SaveAsync(outputStream);
        outputStream.Position = 0;

        // Parse again
        var result2 = await OpmlDocument.ParseAsync(outputStream);

        // Verify custom attributes preserved
        await Assert.That(result2.Document!.Body.Outlines[0].CustomAttributes["myCustom"]).IsEqualTo("value");
        await Assert.That(result2.Document.Body.Outlines[0].CustomAttributes["anotherOne"]).IsEqualTo("123");
    }

    [Test]
    public async Task RoundTrip_DeepNesting_PreservesStructure()
    {
        var opml = """
            <?xml version="1.0" encoding="UTF-8"?>
            <opml version="2.0">
              <head/>
              <body>
                <outline text="Level 0">
                  <outline text="Level 1">
                    <outline text="Level 2">
                      <outline text="Level 3">
                        <outline text="Level 4"/>
                      </outline>
                    </outline>
                  </outline>
                </outline>
              </body>
            </opml>
            """;

        // Parse
        using var inputStream = new MemoryStream(Encoding.UTF8.GetBytes(opml));
        var result1 = await OpmlDocument.ParseAsync(inputStream);

        // Serialize
        using var outputStream = new MemoryStream();
        await result1.Document!.SaveAsync(outputStream);
        outputStream.Position = 0;

        // Parse again
        var result2 = await OpmlDocument.ParseAsync(outputStream);

        // Verify deep nesting preserved
        var level4 = result2.Document!.Body.Outlines[0]
            .Children[0].Children[0].Children[0].Children[0];
        await Assert.That(level4.Text).IsEqualTo("Level 4");
    }

    [Test]
    public async Task RoundTrip_SpecialCharacters_PreservedCorrectly()
    {
        var opml = """
            <?xml version="1.0" encoding="UTF-8"?>
            <opml version="2.0">
              <head/>
              <body>
                <outline text="Tom &amp; Jerry &lt;show&gt;"/>
              </body>
            </opml>
            """;

        // Parse
        using var inputStream = new MemoryStream(Encoding.UTF8.GetBytes(opml));
        var result1 = await OpmlDocument.ParseAsync(inputStream);

        // Serialize
        using var outputStream = new MemoryStream();
        await result1.Document!.SaveAsync(outputStream);
        outputStream.Position = 0;

        // Parse again
        var result2 = await OpmlDocument.ParseAsync(outputStream);

        // Verify text decoded and preserved
        await Assert.That(result2.Document!.Body.Outlines[0].Text).IsEqualTo("Tom & Jerry <show>");
    }
}
