using Microsoft.Extensions.Logging;

namespace Rocket.OPML;

/// <summary>
/// Options for parsing OPML documents.
/// </summary>
public sealed record OpmlParserOptions(
    int MaxDepth = 1000,
    long MaxDocumentSize = 100_000_000,
    int MaxStringLength = 10_000,
    bool NamespaceAware = true,
    IHttpClientFactory? HttpClientFactory = null,
    ILogger? Logger = null)
{
    /// <summary>
    /// Default parser options.
    /// </summary>
    public static OpmlParserOptions Default { get; } = new();
}
