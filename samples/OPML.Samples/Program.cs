using System.Text;
using Rocket.OPML;

Console.WriteLine("OPML Library Samples");
Console.WriteLine("====================\n");

// Sample 1: Parse an OPML document
Console.WriteLine("1. Parsing an OPML document:");
var sampleOpml = """
    <?xml version="1.0" encoding="UTF-8"?>
    <opml version="2.0">
      <head>
        <title>My RSS Feeds</title>
        <ownerName>John Doe</ownerName>
        <ownerEmail>john@example.com</ownerEmail>
      </head>
      <body>
        <outline text="Technology">
          <outline text=".NET Blog" type="rss"
                   xmlUrl="https://devblogs.microsoft.com/dotnet/feed/"
                   htmlUrl="https://devblogs.microsoft.com/dotnet/"/>
          <outline text="Hacker News" type="rss"
                   xmlUrl="https://news.ycombinator.com/rss"
                   htmlUrl="https://news.ycombinator.com/"/>
        </outline>
        <outline text="News">
          <outline text="BBC World" type="rss"
                   xmlUrl="http://feeds.bbci.co.uk/news/world/rss.xml"
                   htmlUrl="https://www.bbc.com/news/world"/>
        </outline>
      </body>
    </opml>
    """;

using var stream = new MemoryStream(Encoding.UTF8.GetBytes(sampleOpml));
var parseResult = await OpmlDocument.ParseAsync(stream);

if (parseResult.IsSuccess)
{
    var doc = parseResult.Document!;
    Console.WriteLine($"   Title: {doc.Head.Title}");
    Console.WriteLine($"   Owner: {doc.Head.OwnerInfo.Name}");
    Console.WriteLine($"   Top-level outlines: {doc.Body.Outlines.Count}");
}

// Sample 2: Query RSS feeds
Console.WriteLine("\n2. Finding all RSS feeds:");
var feeds = parseResult.Document!.RssFeeds().ToList();
foreach (var feed in feeds)
{
    Console.WriteLine($"   - {feed.Text}: {feed.XmlUrl}");
}

// Sample 3: Navigate with depth
Console.WriteLine("\n3. Outline hierarchy with depths:");
foreach (var (outline, depth) in parseResult.Document!.WithDepth())
{
    var indent = new string(' ', depth * 3);
    Console.WriteLine($"   {indent}[{depth}] {outline.Text}");
}

// Sample 4: Create a new document
Console.WriteLine("\n4. Creating a new OPML document:");
var newDoc = new OpmlDocument(
    new Head(
        Title: "My New Subscriptions",
        DateInfo: new Head.Dates(DateTimeOffset.Now, DateTimeOffset.Now),
        OwnerInfo: new Head.Owner("Jane Doe", "jane@example.com", null),
        WindowState: Head.Window.Empty,
        Docs: "http://opml.org/spec2.opml",
        CustomElements: System.Collections.Immutable.ImmutableDictionary<string, string>.Empty),
    new Body([
        new Outline
        {
            Text = "Podcasts",
            Children = [
                new Outline { Text = "Tech Weekly", Type = "rss", XmlUrl = "https://example.com/tech.xml" },
                new Outline { Text = "Science Hour", Type = "rss", XmlUrl = "https://example.com/science.xml" }
            ]
        }
    ]));

Console.WriteLine($"   Created document with title: {newDoc.Head.Title}");
Console.WriteLine($"   Total feeds: {newDoc.RssFeeds().Count()}");

// Sample 5: Validate a document
Console.WriteLine("\n5. Validating a document:");
var validationResult = newDoc.Validate();
Console.WriteLine($"   Is valid: {validationResult.IsValid}");
if (validationResult.Diagnostics.Count > 0)
{
    foreach (var diagnostic in validationResult.Diagnostics)
    {
        Console.WriteLine($"   - [{diagnostic.Severity}] {diagnostic.Message}");
    }
}

// Sample 6: Save to stream
Console.WriteLine("\n6. Serializing to XML:");
using var outputStream = new MemoryStream();
await newDoc.SaveAsync(outputStream);
outputStream.Position = 0;
using var reader = new StreamReader(outputStream);
var xml = await reader.ReadToEndAsync();
Console.WriteLine(xml);

// Sample 7: Compare two documents
Console.WriteLine("\n7. Comparing two document bodies:");
var modifiedDoc = newDoc with
{
    Body = new Body([
        new Outline
        {
            Text = "Podcasts",
            Children = [
                new Outline { Text = "Tech Weekly", Type = "rss", XmlUrl = "https://example.com/tech.xml" },
                // Science Hour removed, News added
                new Outline { Text = "Daily News", Type = "rss", XmlUrl = "https://example.com/news.xml" }
            ]
        }
    ])
};

var diff = OpmlDiff.Diff(newDoc.Body, modifiedDoc.Body);
Console.WriteLine($"   Changes detected: {diff.HasChanges}");
Console.WriteLine($"   Added: {diff.Added.Count()}, Removed: {diff.Removed.Count()}, Modified: {diff.Modified.Count()}");

Console.WriteLine("\nSamples completed!");
