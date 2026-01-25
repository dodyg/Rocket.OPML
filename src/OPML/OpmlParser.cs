using System.Collections.Immutable;
using System.Globalization;
using System.Net;
using System.Runtime.CompilerServices;
using System.Xml;
using Microsoft.Extensions.Logging;

namespace Rocket.OPML;

/// <summary>
/// Internal parser for OPML documents.
/// </summary>
internal static partial class OpmlParser
{
    private static readonly string[] Rfc822DateFormats =
    [
        "ddd, dd MMM yyyy HH:mm:ss zzz",
        "ddd, dd MMM yyyy HH:mm:ss 'GMT'",
        "ddd, dd MMM yyyy HH:mm:ss",
        "dd MMM yyyy HH:mm:ss zzz",
        "dd MMM yyyy HH:mm:ss 'GMT'",
        "dd MMM yyyy HH:mm:ss",
        "yyyy-MM-ddTHH:mm:sszzz",
        "yyyy-MM-ddTHH:mm:ss.fffzzz",
        "yyyy-MM-dd"
    ];

    public static async Task<ParseResult<OpmlDocument>> ParseAsync(
        Stream stream,
        OpmlParserOptions options,
        CancellationToken cancellationToken)
    {
        var diagnostics = ImmutableList<ParseDiagnostic>.Empty.ToBuilder();
        var settings = CreateXmlReaderSettings(options);

        try
        {
            using var reader = XmlReader.Create(stream, settings);

            // Move to root element
            while (await reader.ReadAsync())
            {
                if (reader.NodeType == XmlNodeType.Element)
                {
                    break;
                }
            }

            if (reader.NodeType != XmlNodeType.Element || !string.Equals(reader.LocalName, "opml", StringComparison.OrdinalIgnoreCase))
            {
                return ParseResult<OpmlDocument>.Failure(ParseErrorCode.MissingOpmlElement, "Root element must be 'opml'");
            }

            var version = reader.GetAttribute("version");
            if (string.IsNullOrEmpty(version))
            {
                diagnostics.Add(ParseDiagnostic.Warning(ParseErrorCode.MissingVersion, "Missing version attribute, assuming 2.0"));
            }
            else if (version != "2.0" && version != "1.0" && version != "1.1")
            {
                diagnostics.Add(ParseDiagnostic.Warning(ParseErrorCode.UnsupportedVersion, $"Unsupported version '{version}', parsing as 2.0"));
            }

            Head? head = null;
            Body? body = null;

            while (await reader.ReadAsync())
            {
                if (reader.NodeType == XmlNodeType.Element)
                {
                    switch (reader.LocalName.ToLowerInvariant())
                    {
                        case "head":
                            head = await ParseHeadAsync(reader, options, diagnostics, cancellationToken);
                            break;
                        case "body":
                            body = await ParseBodyAsync(reader, options, diagnostics, 0, cancellationToken);
                            break;
                    }
                }
            }

            if (body is null)
            {
                return ParseResult<OpmlDocument>.Failure(ParseErrorCode.MissingBody, "Missing required 'body' element");
            }

            var document = new OpmlDocument(head ?? Head.Empty, body);

            LogDiagnostics(options.Logger, diagnostics);

            return ParseResult<OpmlDocument>.Success(document, diagnostics.ToImmutable());
        }
        catch (XmlException)
        {
            throw; // Let XmlException bubble up as per spec
        }
    }

    public static async Task<Head> GetHeadAsync(
        Stream stream,
        OpmlParserOptions options,
        CancellationToken cancellationToken)
    {
        var diagnostics = ImmutableList<ParseDiagnostic>.Empty.ToBuilder();
        var settings = CreateXmlReaderSettings(options);

        using var reader = XmlReader.Create(stream, settings);

        // Move to root element
        while (await reader.ReadAsync())
        {
            if (reader.NodeType == XmlNodeType.Element && string.Equals(reader.LocalName, "opml", StringComparison.OrdinalIgnoreCase))
            {
                break;
            }
        }

        while (await reader.ReadAsync())
        {
            if (reader.NodeType == XmlNodeType.Element && string.Equals(reader.LocalName, "head", StringComparison.OrdinalIgnoreCase))
            {
                return await ParseHeadAsync(reader, options, diagnostics, cancellationToken);
            }

            // Stop if we hit body (head comes before body)
            if (reader.NodeType == XmlNodeType.Element && string.Equals(reader.LocalName, "body", StringComparison.OrdinalIgnoreCase))
            {
                break;
            }
        }

        return Head.Empty;
    }

    public static async IAsyncEnumerable<OutlineNode> StreamOutlinesAsync(
        Stream stream,
        OpmlParserOptions options,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var diagnostics = ImmutableList<ParseDiagnostic>.Empty.ToBuilder();
        var settings = CreateXmlReaderSettings(options);

        using var reader = XmlReader.Create(stream, settings);

        // Find body element
        while (await reader.ReadAsync())
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (reader.NodeType == XmlNodeType.Element && string.Equals(reader.LocalName, "body", StringComparison.OrdinalIgnoreCase))
            {
                break;
            }
        }

        if (reader.NodeType != XmlNodeType.Element)
        {
            yield break;
        }

        var pathStack = new Stack<string>();
        var depthStack = new Stack<int>();
        var currentDepth = 0;

        while (await reader.ReadAsync())
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (reader.NodeType == XmlNodeType.Element && string.Equals(reader.LocalName, "outline", StringComparison.OrdinalIgnoreCase))
            {
                if (currentDepth >= options.MaxDepth)
                {
                    diagnostics.Add(ParseDiagnostic.Warning(ParseErrorCode.MaxDepthExceeded, $"Maximum depth {options.MaxDepth} exceeded"));
                    continue;
                }

                var outline = ParseOutlineElement(reader, options, diagnostics);
                var parentPath = pathStack.Count > 0 ? string.Join("/", pathStack.Reverse()) : "";

                yield return new OutlineNode(outline, currentDepth, parentPath);

                if (!reader.IsEmptyElement)
                {
                    pathStack.Push(outline.Text);
                    depthStack.Push(currentDepth);
                    currentDepth++;
                }
            }
            else if (reader.NodeType == XmlNodeType.EndElement)
            {
                if (string.Equals(reader.LocalName, "outline", StringComparison.OrdinalIgnoreCase))
                {
                    if (pathStack.Count > 0)
                    {
                        pathStack.Pop();
                        currentDepth = depthStack.Pop();
                    }
                }
                else if (string.Equals(reader.LocalName, "body", StringComparison.OrdinalIgnoreCase))
                {
                    break;
                }
            }
        }
    }

    private static async Task<Head> ParseHeadAsync(
        XmlReader reader,
        OpmlParserOptions options,
        ImmutableList<ParseDiagnostic>.Builder diagnostics,
        CancellationToken cancellationToken)
    {
        string? title = null;
        DateTimeOffset? dateCreated = null;
        DateTimeOffset? dateModified = null;
        string? ownerName = null;
        string? ownerEmail = null;
        string? ownerId = null;
        int? windowTop = null;
        int? windowLeft = null;
        int? windowBottom = null;
        int? windowRight = null;
        int? vertScrollState = null;
        string? docs = null;
        var customElements = ImmutableDictionary<string, string>.Empty.ToBuilder();

        if (reader.IsEmptyElement)
        {
            return Head.Empty;
        }

        var depth = reader.Depth;

        while (await reader.ReadAsync())
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (reader.NodeType == XmlNodeType.EndElement && reader.Depth == depth)
            {
                break;
            }

            if (reader.NodeType == XmlNodeType.Element)
            {
                var elementName = reader.LocalName.ToLowerInvariant();
                var isEmptyElement = reader.IsEmptyElement;
                string content;

                if (isEmptyElement)
                {
                    content = string.Empty;
                }
                else
                {
                    content = await ReadElementTextAsync(reader);
                }

                switch (elementName)
                {
                    case "title":
                        title = content;
                        break;
                    case "datecreated":
                        dateCreated = ParseRfc822Date(content, diagnostics);
                        break;
                    case "datemodified":
                        dateModified = ParseRfc822Date(content, diagnostics);
                        break;
                    case "ownername":
                        ownerName = content;
                        break;
                    case "owneremail":
                        ownerEmail = content;
                        break;
                    case "ownerid":
                        ownerId = content;
                        break;
                    case "docs":
                        docs = content;
                        break;
                    case "windowtop":
                        windowTop = ParseInt(content, diagnostics);
                        break;
                    case "windowleft":
                        windowLeft = ParseInt(content, diagnostics);
                        break;
                    case "windowbottom":
                        windowBottom = ParseInt(content, diagnostics);
                        break;
                    case "windowright":
                        windowRight = ParseInt(content, diagnostics);
                        break;
                    case "vertscrollstate":
                        vertScrollState = ParseInt(content, diagnostics);
                        break;
                    case "expansionstate":
                        // Ignored per spec
                        break;
                    default:
                        customElements[elementName] = content;
                        break;
                }
            }
        }

        return new Head(
            Title: title,
            DateInfo: new Head.Dates(dateCreated, dateModified),
            OwnerInfo: new Head.Owner(ownerName, ownerEmail, ownerId),
            WindowState: new Head.Window(windowTop, windowLeft, windowBottom, windowRight, vertScrollState),
            Docs: docs,
            CustomElements: customElements.ToImmutable());
    }

    private static async Task<string> ReadElementTextAsync(XmlReader reader)
    {
        var depth = reader.Depth;
        var textBuilder = new System.Text.StringBuilder();

        while (await reader.ReadAsync())
        {
            if (reader.NodeType == XmlNodeType.EndElement && reader.Depth == depth)
            {
                break;
            }

            if (reader.NodeType == XmlNodeType.Text || reader.NodeType == XmlNodeType.CDATA)
            {
                textBuilder.Append(reader.Value);
            }
        }

        return textBuilder.ToString();
    }

    private static async Task<Body> ParseBodyAsync(
        XmlReader reader,
        OpmlParserOptions options,
        ImmutableList<ParseDiagnostic>.Builder diagnostics,
        int currentDepth,
        CancellationToken cancellationToken)
    {
        var outlines = ImmutableList<Outline>.Empty.ToBuilder();

        if (reader.IsEmptyElement)
        {
            return Body.Empty;
        }

        var depth = reader.Depth;

        while (await reader.ReadAsync())
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (reader.NodeType == XmlNodeType.EndElement && reader.Depth == depth)
            {
                break;
            }

            if (reader.NodeType == XmlNodeType.Element && string.Equals(reader.LocalName, "outline", StringComparison.OrdinalIgnoreCase))
            {
                var outline = await ParseOutlineAsync(reader, options, diagnostics, currentDepth, cancellationToken);
                outlines.Add(outline);
            }
        }

        return new Body(outlines.ToImmutable());
    }

    private static async Task<Outline> ParseOutlineAsync(
        XmlReader reader,
        OpmlParserOptions options,
        ImmutableList<ParseDiagnostic>.Builder diagnostics,
        int currentDepth,
        CancellationToken cancellationToken)
    {
        if (currentDepth >= options.MaxDepth)
        {
            diagnostics.Add(ParseDiagnostic.Warning(ParseErrorCode.MaxDepthExceeded, $"Maximum depth {options.MaxDepth} exceeded"));
        }

        var outline = ParseOutlineElement(reader, options, diagnostics);

        if (reader.IsEmptyElement)
        {
            return outline;
        }

        var children = ImmutableList<Outline>.Empty.ToBuilder();
        var depth = reader.Depth;

        while (await reader.ReadAsync())
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (reader.NodeType == XmlNodeType.EndElement && reader.Depth == depth)
            {
                break;
            }

            if (reader.NodeType == XmlNodeType.Element && string.Equals(reader.LocalName, "outline", StringComparison.OrdinalIgnoreCase))
            {
                var child = await ParseOutlineAsync(reader, options, diagnostics, currentDepth + 1, cancellationToken);
                children.Add(child);
            }
        }

        return outline with { Children = children.ToImmutable() };
    }

    private static Outline ParseOutlineElement(
        XmlReader reader,
        OpmlParserOptions options,
        ImmutableList<ParseDiagnostic>.Builder diagnostics)
    {
        var text = reader.GetAttribute("text");
        var textRaw = text;

        if (string.IsNullOrEmpty(text))
        {
            diagnostics.Add(ParseDiagnostic.Warning(ParseErrorCode.MissingTextAttribute, "Outline missing required 'text' attribute"));
            text = "";
        }
        else
        {
            text = WebUtility.HtmlDecode(text);
        }

        if (text.Length > options.MaxStringLength)
        {
            diagnostics.Add(ParseDiagnostic.Warning(ParseErrorCode.StringTooLong, $"Text exceeds maximum length {options.MaxStringLength}"));
            text = text[..options.MaxStringLength];
        }

        var type = reader.GetAttribute("type");
        var isComment = ParseBool(reader.GetAttribute("isComment"), diagnostics);
        var isBreakpoint = ParseBool(reader.GetAttribute("isBreakpoint"), diagnostics);
        var created = ParseRfc822Date(reader.GetAttribute("created"), diagnostics);
        var category = reader.GetAttribute("category");
        var xmlUrl = reader.GetAttribute("xmlUrl");
        var htmlUrl = reader.GetAttribute("htmlUrl");
        var url = reader.GetAttribute("url");
        var description = reader.GetAttribute("description");
        var language = reader.GetAttribute("language");
        var title = reader.GetAttribute("title");
        var version = reader.GetAttribute("version");

        // Collect custom attributes
        var customAttributes = ImmutableDictionary<string, string>.Empty.ToBuilder();
        var knownAttributes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "text", "type", "isComment", "isBreakpoint", "created", "category",
            "xmlUrl", "htmlUrl", "url", "description", "language", "title", "version"
        };

        if (reader.HasAttributes)
        {
            for (var i = 0; i < reader.AttributeCount; i++)
            {
                reader.MoveToAttribute(i);
                if (!knownAttributes.Contains(reader.LocalName))
                {
                    customAttributes[reader.LocalName] = reader.Value;
                }
            }
            reader.MoveToElement();
        }

        return new Outline
        {
            Text = text,
            TextRaw = textRaw,
            Type = type,
            IsComment = isComment,
            IsBreakpoint = isBreakpoint,
            Created = created,
            Categories = category is not null ? Category.ParseMultiple(category).ToImmutableList() : [],
            XmlUrl = xmlUrl is not null ? OpmlUrl.Parse(xmlUrl) : null,
            HtmlUrl = htmlUrl is not null ? OpmlUrl.Parse(htmlUrl) : null,
            Url = url is not null ? OpmlUrl.Parse(url) : null,
            Description = description,
            Language = language,
            Title = title,
            Version = version,
            CustomAttributes = customAttributes.ToImmutable()
        };
    }

    private static DateTimeOffset? ParseRfc822Date(string? value, ImmutableList<ParseDiagnostic>.Builder diagnostics)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        foreach (var format in Rfc822DateFormats)
        {
            if (DateTimeOffset.TryParseExact(value, format, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out var result))
            {
                return result;
            }
        }

        // Try general parsing as fallback
        if (DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out var fallbackResult))
        {
            return fallbackResult;
        }

        diagnostics.Add(ParseDiagnostic.Warning(ParseErrorCode.MalformedDate, $"Could not parse date '{value}'"));
        return null;
    }

    private static int? ParseInt(string? value, ImmutableList<ParseDiagnostic>.Builder diagnostics)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
        {
            return result;
        }

        diagnostics.Add(ParseDiagnostic.Warning(ParseErrorCode.MalformedInteger, $"Could not parse integer '{value}'"));
        return null;
    }

    private static bool? ParseBool(string? value, ImmutableList<ParseDiagnostic>.Builder diagnostics)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (string.Equals(value, "true", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (string.Equals(value, "false", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        diagnostics.Add(ParseDiagnostic.Warning(ParseErrorCode.MalformedBoolean, $"Could not parse boolean '{value}'"));
        return null;
    }

    private static XmlReaderSettings CreateXmlReaderSettings(OpmlParserOptions options)
    {
        return new XmlReaderSettings
        {
            Async = true,
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersFromEntities = options.MaxStringLength,
            MaxCharactersInDocument = options.MaxDocumentSize,
            IgnoreWhitespace = true,
            IgnoreComments = true,
            IgnoreProcessingInstructions = true
        };
    }

    private static void LogDiagnostics(ILogger? logger, ImmutableList<ParseDiagnostic>.Builder diagnostics)
    {
        if (logger is null)
        {
            return;
        }

        foreach (var diagnostic in diagnostics)
        {
            if (diagnostic.Severity == DiagnosticSeverity.Warning)
            {
                LogWarning(logger, diagnostic.Code, diagnostic.Message);
            }
            else
            {
                LogError(logger, diagnostic.Code, diagnostic.Message);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "{Code}: {Message}")]
    private static partial void LogWarning(ILogger logger, ParseErrorCode code, string message);

    [LoggerMessage(Level = LogLevel.Error, Message = "{Code}: {Message}")]
    private static partial void LogError(ILogger logger, ParseErrorCode code, string message);
}
