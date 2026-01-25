using System.Globalization;
using System.Net;
using System.Text;
using System.Xml;

namespace Rocket.OPML;

/// <summary>
/// Internal serializer for OPML documents.
/// </summary>
internal static class OpmlSerializer
{
    public static async Task SaveAsync(
        OpmlDocument document,
        Stream stream,
        bool validate,
        CancellationToken cancellationToken)
    {
        if (validate)
        {
            var result = document.Validate();
            if (!result.IsValid)
            {
                var firstError = result.Errors.First();
                throw new InvalidOperationException($"Validation failed: {firstError.Code} - {firstError.Message}");
            }
        }

        var settings = new XmlWriterSettings
        {
            Async = true,
            Encoding = new UTF8Encoding(false),
            Indent = true,
            IndentChars = "  ",
            NewLineChars = "\n",
            NewLineHandling = NewLineHandling.Replace,
            OmitXmlDeclaration = false
        };

        await using var writer = XmlWriter.Create(stream, settings);

        await writer.WriteStartDocumentAsync();

        // opml element
        await writer.WriteStartElementAsync(null, "opml", null);
        await writer.WriteAttributeStringAsync(null, "version", null, OpmlDocument.Version);

        // head element
        await WriteHeadAsync(writer, document.Head, cancellationToken);

        // body element
        await WriteBodyAsync(writer, document.Body, cancellationToken);

        await writer.WriteEndElementAsync(); // opml
        await writer.WriteEndDocumentAsync();
        await writer.FlushAsync();
    }

    private static async Task WriteHeadAsync(XmlWriter writer, Head head, CancellationToken cancellationToken)
    {
        await writer.WriteStartElementAsync(null, "head", null);

        if (head.Title is not null)
        {
            await WriteElementAsync(writer, "title", head.Title);
        }

        if (head.DateInfo.Created.HasValue)
        {
            await WriteElementAsync(writer, "dateCreated", FormatRfc822Date(head.DateInfo.Created.Value));
        }

        if (head.DateInfo.Modified.HasValue)
        {
            await WriteElementAsync(writer, "dateModified", FormatRfc822Date(head.DateInfo.Modified.Value));
        }

        if (head.OwnerInfo.Name is not null)
        {
            await WriteElementAsync(writer, "ownerName", head.OwnerInfo.Name);
        }

        if (head.OwnerInfo.Email is not null)
        {
            await WriteElementAsync(writer, "ownerEmail", head.OwnerInfo.Email);
        }

        if (head.OwnerInfo.Id is not null)
        {
            await WriteElementAsync(writer, "ownerId", head.OwnerInfo.Id);
        }

        if (head.Docs is not null)
        {
            await WriteElementAsync(writer, "docs", head.Docs);
        }

        if (head.WindowState.Top.HasValue)
        {
            await WriteElementAsync(writer, "windowTop", head.WindowState.Top.Value.ToString(CultureInfo.InvariantCulture));
        }

        if (head.WindowState.Left.HasValue)
        {
            await WriteElementAsync(writer, "windowLeft", head.WindowState.Left.Value.ToString(CultureInfo.InvariantCulture));
        }

        if (head.WindowState.Bottom.HasValue)
        {
            await WriteElementAsync(writer, "windowBottom", head.WindowState.Bottom.Value.ToString(CultureInfo.InvariantCulture));
        }

        if (head.WindowState.Right.HasValue)
        {
            await WriteElementAsync(writer, "windowRight", head.WindowState.Right.Value.ToString(CultureInfo.InvariantCulture));
        }

        if (head.WindowState.VertScrollState.HasValue)
        {
            await WriteElementAsync(writer, "vertScrollState", head.WindowState.VertScrollState.Value.ToString(CultureInfo.InvariantCulture));
        }

        // Write custom elements
        foreach (var (name, value) in head.CustomElements)
        {
            await WriteElementAsync(writer, name, value);
        }

        await writer.WriteEndElementAsync(); // head
    }

    private static async Task WriteBodyAsync(XmlWriter writer, Body body, CancellationToken cancellationToken)
    {
        await writer.WriteStartElementAsync(null, "body", null);

        foreach (var outline in body.Outlines)
        {
            await WriteOutlineAsync(writer, outline, cancellationToken);
        }

        await writer.WriteEndElementAsync(); // body
    }

    private static async Task WriteOutlineAsync(XmlWriter writer, Outline outline, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await writer.WriteStartElementAsync(null, "outline", null);

        // Use raw text if available, otherwise encode the text
        var textValue = outline.TextRaw ?? WebUtility.HtmlEncode(outline.Text);
        await writer.WriteAttributeStringAsync(null, "text", null, textValue);

        if (outline.Type is not null)
        {
            await writer.WriteAttributeStringAsync(null, "type", null, outline.Type);
        }

        if (outline.IsComment.HasValue)
        {
            await writer.WriteAttributeStringAsync(null, "isComment", null, outline.IsComment.Value.ToString().ToLowerInvariant());
        }

        if (outline.IsBreakpoint.HasValue)
        {
            await writer.WriteAttributeStringAsync(null, "isBreakpoint", null, outline.IsBreakpoint.Value.ToString().ToLowerInvariant());
        }

        if (outline.Created.HasValue)
        {
            await writer.WriteAttributeStringAsync(null, "created", null, FormatRfc822Date(outline.Created.Value));
        }

        if (outline.Categories.Count > 0)
        {
            var categoryString = string.Join(",", outline.Categories.Select(c => c.Original));
            await writer.WriteAttributeStringAsync(null, "category", null, categoryString);
        }

        if (outline.XmlUrl is not null)
        {
            await writer.WriteAttributeStringAsync(null, "xmlUrl", null, outline.XmlUrl.Original);
        }

        if (outline.HtmlUrl is not null)
        {
            await writer.WriteAttributeStringAsync(null, "htmlUrl", null, outline.HtmlUrl.Original);
        }

        if (outline.Url is not null)
        {
            await writer.WriteAttributeStringAsync(null, "url", null, outline.Url.Original);
        }

        if (outline.Description is not null)
        {
            await writer.WriteAttributeStringAsync(null, "description", null, outline.Description);
        }

        if (outline.Language is not null)
        {
            await writer.WriteAttributeStringAsync(null, "language", null, outline.Language);
        }

        if (outline.Title is not null)
        {
            await writer.WriteAttributeStringAsync(null, "title", null, outline.Title);
        }

        if (outline.Version is not null)
        {
            await writer.WriteAttributeStringAsync(null, "version", null, outline.Version);
        }

        // Write custom attributes for round-tripping
        foreach (var (name, value) in outline.CustomAttributes)
        {
            await writer.WriteAttributeStringAsync(null, name, null, value);
        }

        // Write children
        foreach (var child in outline.Children)
        {
            await WriteOutlineAsync(writer, child, cancellationToken);
        }

        await writer.WriteEndElementAsync(); // outline
    }

    private static async Task WriteElementAsync(XmlWriter writer, string name, string value)
    {
        await writer.WriteStartElementAsync(null, name, null);
        await writer.WriteStringAsync(value);
        await writer.WriteEndElementAsync();
    }

    private static string FormatRfc822Date(DateTimeOffset date)
    {
        return date.ToString("ddd, dd MMM yyyy HH:mm:ss zzz", CultureInfo.InvariantCulture);
    }
}
