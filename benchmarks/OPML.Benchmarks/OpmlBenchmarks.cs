using System.Text;
using BenchmarkDotNet.Attributes;
using Rocket.OPML;

namespace OPML.Benchmarks;

[MemoryDiagnoser]
[SimpleJob]
public class OpmlBenchmarks
{
    private byte[] _smallDocument = null!;
    private byte[] _mediumDocument = null!;
    private byte[] _largeDocument = null!;
    private OpmlDocument _documentToSerialize = null!;

    [GlobalSetup]
    public void Setup()
    {
        _smallDocument = Encoding.UTF8.GetBytes(GenerateOpml(10));
        _mediumDocument = Encoding.UTF8.GetBytes(GenerateOpml(100));
        _largeDocument = Encoding.UTF8.GetBytes(GenerateOpml(1000));

        using var stream = new MemoryStream(_mediumDocument);
        var result = OpmlDocument.ParseAsync(stream).GetAwaiter().GetResult();
        _documentToSerialize = result.Document!;
    }

    [Benchmark]
    public async Task<ParseResult<OpmlDocument>> ParseSmallDocument()
    {
        using var stream = new MemoryStream(_smallDocument);
        return await OpmlDocument.ParseAsync(stream);
    }

    [Benchmark]
    public async Task<ParseResult<OpmlDocument>> ParseMediumDocument()
    {
        using var stream = new MemoryStream(_mediumDocument);
        return await OpmlDocument.ParseAsync(stream);
    }

    [Benchmark]
    public async Task<ParseResult<OpmlDocument>> ParseLargeDocument()
    {
        using var stream = new MemoryStream(_largeDocument);
        return await OpmlDocument.ParseAsync(stream);
    }

    [Benchmark]
    public async Task SerializeDocument()
    {
        using var stream = new MemoryStream();
        await _documentToSerialize.SaveAsync(stream);
    }

    [Benchmark]
    public async Task<int> StreamOutlines()
    {
        using var stream = new MemoryStream(_largeDocument);
        var count = 0;
        await foreach (var node in OpmlDocument.StreamOutlinesAsync(stream))
        {
            count++;
        }
        return count;
    }

    [Benchmark]
    public ValidationResult ValidateDocument()
    {
        return _documentToSerialize.Validate();
    }

    [Benchmark]
    public List<Outline> QueryRssFeeds()
    {
        return _documentToSerialize.RssFeeds().ToList();
    }

    private static string GenerateOpml(int outlineCount)
    {
        var sb = new StringBuilder();
        sb.AppendLine("""<?xml version="1.0" encoding="UTF-8"?>""");
        sb.AppendLine("""<opml version="2.0">""");
        sb.AppendLine("  <head>");
        sb.AppendLine("    <title>Benchmark Document</title>");
        sb.AppendLine("  </head>");
        sb.AppendLine("  <body>");

        for (var i = 0; i < outlineCount / 10; i++)
        {
            sb.AppendLine(System.Globalization.CultureInfo.InvariantCulture, $"""    <outline text="Category {i}">""");
            for (var j = 0; j < 10; j++)
            {
                var idx = i * 10 + j;
                sb.AppendLine(System.Globalization.CultureInfo.InvariantCulture, $"""      <outline text="Feed {idx}" type="rss" xmlUrl="https://example.com/feed{idx}.xml" htmlUrl="https://example.com/site{idx}"/>""");
            }
            sb.AppendLine("    </outline>");
        }

        sb.AppendLine("  </body>");
        sb.AppendLine("</opml>");
        return sb.ToString();
    }
}
