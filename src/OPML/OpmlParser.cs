using System.Collections.Immutable;
using System.Globalization;
using System.Net;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using CloudNimble.Text.Xml;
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
        var buffer = await ReadAllBytesAsync(stream, options, cancellationToken);

        if (!TryNormalizeEncoding(buffer, options, out buffer, out var encodingError))
        {
            return ParseResult<OpmlDocument>.Failure(ParseErrorCode.UnsupportedEncoding, encodingError!);
        }

        return ParseCore(buffer, options, cancellationToken);
    }

    public static async Task<Head> GetHeadAsync(
        Stream stream,
        OpmlParserOptions options,
        CancellationToken cancellationToken)
    {
        var buffer = await ReadAllBytesAsync(stream, options, cancellationToken);
        TryNormalizeEncoding(buffer, options, out buffer, out _);
        return GetHeadCore(buffer, options, cancellationToken);
    }

    public static async IAsyncEnumerable<OutlineNode> StreamOutlinesAsync(
        Stream stream,
        OpmlParserOptions options,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var buffer = await ReadAllBytesAsync(stream, options, cancellationToken);
        TryNormalizeEncoding(buffer, options, out buffer, out _);

        // Utf8XmlReader is a ref struct and cannot live across a yield, so the outlines are
        // collected synchronously from the in-memory buffer and then yielded.
        var nodes = CollectOutlines(buffer, options, cancellationToken);

        foreach (var node in nodes)
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return node;
        }
    }

    private static async Task<byte[]> ReadAllBytesAsync(Stream stream, OpmlParserOptions options, CancellationToken cancellationToken)
    {
        using var memory = new MemoryStream();
        var chunk = new byte[81920];

        while (true)
        {
            var read = await stream.ReadAsync(chunk.AsMemory(), cancellationToken);
            if (read == 0)
            {
                break;
            }

            memory.Write(chunk, 0, read);

            // Stop buffering once the limit is exceeded; the reader reports the violation.
            if (options.MaxDocumentSize > 0 && memory.Length > options.MaxDocumentSize)
            {
                break;
            }
        }

        return memory.ToArray();
    }

    [GeneratedRegex("""^\uFEFF?\s*<\?xml\s[^>]*?encoding\s*=\s*(?:"([^"]*)"|'([^']*)')""", RegexOptions.IgnoreCase)]
    private static partial Regex XmlDeclarationEncodingRegex();

    /// <summary>
    /// XmlEssentials only reads UTF-8. When the XML declaration names another supported encoding,
    /// decode the input accordingly and re-encode it as UTF-8 with an updated declaration.
    /// On failure the original buffer is returned unchanged.
    /// </summary>
    private static bool TryNormalizeEncoding(byte[] buffer, OpmlParserOptions options, out byte[] result, out string? error)
    {
        result = buffer;
        error = null;

        // Inspect only the XML declaration, which is ASCII-compatible in the encodings we support.
        var headLength = Math.Min(buffer.Length, 512);
        var head = System.Text.Encoding.Latin1.GetString(buffer, 0, headLength);
        var match = XmlDeclarationEncodingRegex().Match(head);

        if (!match.Success)
        {
            return true;
        }

        var name = match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value;

        if (string.Equals(name, "utf-8", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(name, "utf8", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        System.Text.Encoding? encoding;
        try
        {
            encoding = System.Text.Encoding.GetEncoding(name);
        }
        catch (ArgumentException)
        {
            encoding = System.Text.CodePagesEncodingProvider.Instance.GetEncoding(name);
        }

        // Only single-byte encodings are supported; UTF-16/32 and multi-byte encodings cannot be sniffed this way.
        if (encoding is null || !encoding.IsSingleByte)
        {
            error = $"XML encoding '{name}' is not supported";
            return false;
        }

        var text = encoding.GetString(buffer);
        var groups = XmlDeclarationEncodingRegex().Match(text).Groups;
        var value = groups[1].Success ? groups[1] : groups[2];
        text = string.Concat(text.AsSpan(0, value.Index), "UTF-8", text.AsSpan(value.Index + value.Length)).TrimStart('\uFEFF');

        var bytes = System.Text.Encoding.UTF8.GetBytes(text);

        if (options.MaxDocumentSize > 0 && bytes.Length > options.MaxDocumentSize)
        {
            error = "Document exceeds maximum size limit after transcoding to UTF-8";
            return false;
        }

        result = bytes;
        return true;
    }

    private static ParseResult<OpmlDocument> ParseCore(byte[] buffer, OpmlParserOptions options, CancellationToken cancellationToken)
    {
        var diagnostics = ImmutableList<ParseDiagnostic>.Empty.ToBuilder();
        var reader = new Utf8XmlReader(buffer, CreateReaderOptions(options));

        // Move to root element
        while (reader.Read())
        {
            if (reader.TokenType == XmlTokenType.StartElement)
            {
                break;
            }
        }

        if (reader.TokenType != XmlTokenType.StartElement || !LocalNameIs(ref reader, "opml"))
        {
            return ParseResult<OpmlDocument>.Failure(ParseErrorCode.MissingOpmlElement, "Root element must be 'opml'");
        }

        var rootDepth = reader.CurrentDepth;
        var rootIsEmpty = reader.IsEmptyElement;
        var version = ReadAttributes(ref reader).Get("version");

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

        while (!rootIsEmpty && reader.Read())
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (reader.TokenType == XmlTokenType.EndElement && reader.CurrentDepth == rootDepth)
            {
                break;
            }

            if (reader.TokenType == XmlTokenType.StartElement)
            {
                if (LocalNameIs(ref reader, "head"))
                {
                    head = ParseHead(ref reader, diagnostics, cancellationToken);
                }
                else if (LocalNameIs(ref reader, "body"))
                {
                    body = ParseBody(ref reader, options, diagnostics, 0, cancellationToken);
                }
                else if (!reader.IsEmptyElement)
                {
                    reader.Skip();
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

    private static Head GetHeadCore(byte[] buffer, OpmlParserOptions options, CancellationToken cancellationToken)
    {
        var diagnostics = ImmutableList<ParseDiagnostic>.Empty.ToBuilder();
        var reader = new Utf8XmlReader(buffer, CreateReaderOptions(options));

        // Move to root element
        while (reader.Read())
        {
            if (reader.TokenType == XmlTokenType.StartElement && LocalNameIs(ref reader, "opml"))
            {
                break;
            }
        }

        while (reader.Read())
        {
            if (reader.TokenType == XmlTokenType.StartElement && LocalNameIs(ref reader, "head"))
            {
                return ParseHead(ref reader, diagnostics, cancellationToken);
            }

            // Stop if we hit body (head comes before body)
            if (reader.TokenType == XmlTokenType.StartElement && LocalNameIs(ref reader, "body"))
            {
                break;
            }
        }

        return Head.Empty;
    }

    private static List<OutlineNode> CollectOutlines(byte[] buffer, OpmlParserOptions options, CancellationToken cancellationToken)
    {
        var results = new List<OutlineNode>();
        var diagnostics = ImmutableList<ParseDiagnostic>.Empty.ToBuilder();
        var reader = new Utf8XmlReader(buffer, CreateReaderOptions(options));

        // Find body element
        while (reader.Read())
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (reader.TokenType == XmlTokenType.StartElement && LocalNameIs(ref reader, "body"))
            {
                break;
            }
        }

        if (reader.TokenType != XmlTokenType.StartElement)
        {
            return results;
        }

        if (reader.IsEmptyElement)
        {
            return results;
        }

        var pathStack = new Stack<string>();
        var depthStack = new Stack<int>();
        var currentDepth = 0;

        while (reader.Read())
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (reader.TokenType == XmlTokenType.StartElement && LocalNameIs(ref reader, "outline"))
            {
                var isEmpty = reader.IsEmptyElement;

                if (currentDepth >= options.MaxDepth)
                {
                    diagnostics.Add(ParseDiagnostic.Warning(ParseErrorCode.MaxDepthExceeded, $"Maximum depth {options.MaxDepth} exceeded"));
                    continue;
                }

                var outline = ParseOutlineElement(ref reader, options, diagnostics);
                var parentPath = pathStack.Count > 0 ? string.Join("/", pathStack.Reverse()) : "";

                results.Add(new OutlineNode(outline, currentDepth, parentPath));

                if (!isEmpty)
                {
                    pathStack.Push(outline.Text);
                    depthStack.Push(currentDepth);
                    currentDepth++;
                }
            }
            else if (reader.TokenType == XmlTokenType.EndElement)
            {
                if (LocalNameIs(ref reader, "outline"))
                {
                    if (pathStack.Count > 0)
                    {
                        pathStack.Pop();
                        currentDepth = depthStack.Pop();
                    }
                }
                else if (LocalNameIs(ref reader, "body"))
                {
                    break;
                }
            }
        }

        return results;
    }

    private static bool LocalNameIs(ref Utf8XmlReader reader, string name)
    {
        var span = reader.LocalNameSpan;
        Span<char> chars = stackalloc char[Math.Max(span.Length, 1)];
        if (!System.Text.Encoding.UTF8.TryGetChars(span, chars, out var written))
        {
            return false;
        }

        return chars[..written].Equals(name, StringComparison.OrdinalIgnoreCase);
    }

    private static string GetLocalName(ref Utf8XmlReader reader)
    {
        return System.Text.Encoding.UTF8.GetString(reader.LocalNameSpan);
    }

    /// <summary>
    /// Reads all attributes of the current start element, then returns the reader to the element.
    /// </summary>
    private static AttributeSet ReadAttributes(ref Utf8XmlReader reader)
    {
        var attributes = new List<KeyValuePair<string, string>>();

        if (reader.HasAttributes)
        {
            while (reader.MoveToNextAttribute())
            {
                attributes.Add(new KeyValuePair<string, string>(GetLocalName(ref reader), reader.GetString() ?? string.Empty));
            }

            reader.MoveToElement();
        }

        return new AttributeSet(attributes);
    }

    private sealed class AttributeSet(List<KeyValuePair<string, string>> items)
    {
        public List<KeyValuePair<string, string>> Items { get; } = items;

        public string? Get(string name)
        {
            foreach (var item in Items)
            {
                if (string.Equals(item.Key, name, StringComparison.Ordinal))
                {
                    return item.Value;
                }
            }

            return null;
        }
    }

    private static Head ParseHead(
        ref Utf8XmlReader reader,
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

        var depth = reader.CurrentDepth;

        while (reader.Read())
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (reader.TokenType == XmlTokenType.EndElement && reader.CurrentDepth == depth)
            {
                break;
            }

            if (reader.TokenType == XmlTokenType.StartElement)
            {
                var elementName = GetLocalName(ref reader).ToLowerInvariant();
                var content = reader.IsEmptyElement ? string.Empty : ReadElementText(ref reader);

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

    private static string ReadElementText(ref Utf8XmlReader reader)
    {
        var depth = reader.CurrentDepth;
        var textBuilder = new System.Text.StringBuilder();

        while (reader.Read())
        {
            if (reader.TokenType == XmlTokenType.EndElement && reader.CurrentDepth == depth)
            {
                break;
            }

            if (reader.TokenType == XmlTokenType.Text || reader.TokenType == XmlTokenType.CData)
            {
                textBuilder.Append(reader.GetString());
            }
        }

        return textBuilder.ToString();
    }

    private static Body ParseBody(
        ref Utf8XmlReader reader,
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

        var depth = reader.CurrentDepth;

        while (reader.Read())
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (reader.TokenType == XmlTokenType.EndElement && reader.CurrentDepth == depth)
            {
                break;
            }

            if (reader.TokenType == XmlTokenType.StartElement && LocalNameIs(ref reader, "outline"))
            {
                outlines.Add(ParseOutline(ref reader, options, diagnostics, currentDepth, cancellationToken));
            }
        }

        return new Body(outlines.ToImmutable());
    }

    private static Outline ParseOutline(
        ref Utf8XmlReader reader,
        OpmlParserOptions options,
        ImmutableList<ParseDiagnostic>.Builder diagnostics,
        int currentDepth,
        CancellationToken cancellationToken)
    {
        if (currentDepth >= options.MaxDepth)
        {
            diagnostics.Add(ParseDiagnostic.Warning(ParseErrorCode.MaxDepthExceeded, $"Maximum depth {options.MaxDepth} exceeded"));
        }

        var isEmpty = reader.IsEmptyElement;
        var depth = reader.CurrentDepth;
        var outline = ParseOutlineElement(ref reader, options, diagnostics);

        if (isEmpty)
        {
            return outline;
        }

        var children = ImmutableList<Outline>.Empty.ToBuilder();

        while (reader.Read())
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (reader.TokenType == XmlTokenType.EndElement && reader.CurrentDepth == depth)
            {
                break;
            }

            if (reader.TokenType == XmlTokenType.StartElement && LocalNameIs(ref reader, "outline"))
            {
                children.Add(ParseOutline(ref reader, options, diagnostics, currentDepth + 1, cancellationToken));
            }
        }

        return outline with { Children = children.ToImmutable() };
    }

    private static Outline ParseOutlineElement(
        ref Utf8XmlReader reader,
        OpmlParserOptions options,
        ImmutableList<ParseDiagnostic>.Builder diagnostics)
    {
        var attributes = ReadAttributes(ref reader);

        var text = attributes.Get("text");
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

        var type = attributes.Get("type");
        var isComment = ParseBool(attributes.Get("isComment"), diagnostics);
        var isBreakpoint = ParseBool(attributes.Get("isBreakpoint"), diagnostics);
        var created = ParseRfc822Date(attributes.Get("created"), diagnostics);
        var category = attributes.Get("category");
        var xmlUrl = attributes.Get("xmlUrl");
        var htmlUrl = attributes.Get("htmlUrl");
        var url = attributes.Get("url");
        var description = attributes.Get("description");
        var language = attributes.Get("language");
        var title = attributes.Get("title");
        var version = attributes.Get("version");

        // Collect custom attributes
        var customAttributes = ImmutableDictionary<string, string>.Empty.ToBuilder();
        var knownAttributes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "text", "type", "isComment", "isBreakpoint", "created", "category",
            "xmlUrl", "htmlUrl", "url", "description", "language", "title", "version"
        };

        foreach (var (name, value) in attributes.Items)
        {
            if (!knownAttributes.Contains(name))
            {
                customAttributes[name] = value;
            }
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

    private static XmlReaderOptions CreateReaderOptions(OpmlParserOptions options)
    {
        // XmlEssentials rejects DOCTYPE declarations outright, so entity expansion and external entities cannot occur.
        return new XmlReaderOptions
        {
            MaxDocumentByteCount = (int)Math.Min(options.MaxDocumentSize, int.MaxValue),
            WhitespaceHandling = XmlWhitespaceHandling.Insignificant,
            CommentHandling = XmlCommentHandling.Skip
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
