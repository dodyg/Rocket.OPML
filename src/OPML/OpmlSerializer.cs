using System.Globalization;
using System.Net;
using System.Text;
using CloudNimble.Text.Xml;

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

        var options = new XmlWriterOptions
        {
            Indented = true,
            IndentCharacter = ' ',
            IndentSize = 2,
            NewLine = "\n",
            OmitXmlDeclaration = false,
            EmitByteOrderMark = false
        };

        await using var writer = new Utf8XmlWriter(stream, options);

        // opml element
        writer.WriteStartElement("opml");
        writer.WriteAttributeString("version", OpmlDocument.Version);

        // head element
        WriteHead(writer, document.Head, cancellationToken);

        // body element
        WriteBody(writer, document.Body, cancellationToken);

        writer.WriteEndElement(); // opml
        await writer.FlushAsync(cancellationToken);
    }

    private static void WriteHead(Utf8XmlWriter writer, Head head, CancellationToken cancellationToken)
    {
        writer.WriteStartElement("head");

        if (head.Title is not null)
        {
            WriteElement(writer, "title", head.Title);
        }

        if (head.DateInfo.Created.HasValue)
        {
            WriteElement(writer, "dateCreated", FormatRfc822Date(head.DateInfo.Created.Value));
        }

        if (head.DateInfo.Modified.HasValue)
        {
            WriteElement(writer, "dateModified", FormatRfc822Date(head.DateInfo.Modified.Value));
        }

        if (head.OwnerInfo.Name is not null)
        {
            WriteElement(writer, "ownerName", head.OwnerInfo.Name);
        }

        if (head.OwnerInfo.Email is not null)
        {
            WriteElement(writer, "ownerEmail", head.OwnerInfo.Email);
        }

        if (head.OwnerInfo.Id is not null)
        {
            WriteElement(writer, "ownerId", head.OwnerInfo.Id);
        }

        if (head.Docs is not null)
        {
            WriteElement(writer, "docs", head.Docs);
        }

        if (head.WindowState.Top.HasValue)
        {
            WriteElement(writer, "windowTop", head.WindowState.Top.Value.ToString(CultureInfo.InvariantCulture));
        }

        if (head.WindowState.Left.HasValue)
        {
            WriteElement(writer, "windowLeft", head.WindowState.Left.Value.ToString(CultureInfo.InvariantCulture));
        }

        if (head.WindowState.Bottom.HasValue)
        {
            WriteElement(writer, "windowBottom", head.WindowState.Bottom.Value.ToString(CultureInfo.InvariantCulture));
        }

        if (head.WindowState.Right.HasValue)
        {
            WriteElement(writer, "windowRight", head.WindowState.Right.Value.ToString(CultureInfo.InvariantCulture));
        }

        if (head.WindowState.VertScrollState.HasValue)
        {
            WriteElement(writer, "vertScrollState", head.WindowState.VertScrollState.Value.ToString(CultureInfo.InvariantCulture));
        }

        // Write custom elements
        foreach (var (name, value) in head.CustomElements)
        {
            WriteElement(writer, name, value);
        }

        writer.WriteEndElement(); // head
    }

    private static void WriteBody(Utf8XmlWriter writer, Body body, CancellationToken cancellationToken)
    {
        writer.WriteStartElement("body");

        foreach (var outline in body.Outlines)
        {
            WriteOutline(writer, outline, cancellationToken);
        }

        writer.WriteEndElement(); // body
    }

    private static void WriteOutline(Utf8XmlWriter writer, Outline outline, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        writer.WriteStartElement("outline");

        // Use raw text if available, otherwise encode the text
        var textValue = outline.TextRaw ?? WebUtility.HtmlEncode(outline.Text);
        writer.WriteAttributeString("text", textValue);

        if (outline.Type is not null)
        {
            writer.WriteAttributeString("type", outline.Type);
        }

        if (outline.IsComment.HasValue)
        {
            writer.WriteAttributeString("isComment", outline.IsComment.Value.ToString().ToLowerInvariant());
        }

        if (outline.IsBreakpoint.HasValue)
        {
            writer.WriteAttributeString("isBreakpoint", outline.IsBreakpoint.Value.ToString().ToLowerInvariant());
        }

        if (outline.Created.HasValue)
        {
            writer.WriteAttributeString("created", FormatRfc822Date(outline.Created.Value));
        }

        if (outline.Categories.Count > 0)
        {
            var categoryString = string.Join(",", outline.Categories.Select(c => c.Original));
            writer.WriteAttributeString("category", categoryString);
        }

        if (outline.XmlUrl is not null)
        {
            writer.WriteAttributeString("xmlUrl", outline.XmlUrl.Original);
        }

        if (outline.HtmlUrl is not null)
        {
            writer.WriteAttributeString("htmlUrl", outline.HtmlUrl.Original);
        }

        if (outline.Url is not null)
        {
            writer.WriteAttributeString("url", outline.Url.Original);
        }

        if (outline.Description is not null)
        {
            writer.WriteAttributeString("description", outline.Description);
        }

        if (outline.Language is not null)
        {
            writer.WriteAttributeString("language", outline.Language);
        }

        if (outline.Title is not null)
        {
            writer.WriteAttributeString("title", outline.Title);
        }

        if (outline.Version is not null)
        {
            writer.WriteAttributeString("version", outline.Version);
        }

        // Write custom attributes for round-tripping
        foreach (var (name, value) in outline.CustomAttributes)
        {
            writer.WriteAttributeString(name, value);
        }

        // Write children
        foreach (var child in outline.Children)
        {
            WriteOutline(writer, child, cancellationToken);
        }

        writer.WriteEndElement(); // outline
    }

    private static void WriteElement(Utf8XmlWriter writer, string name, string value)
    {
        writer.WriteStartElement(name);
        writer.WriteStringValue(value);
        writer.WriteEndElement();
    }

    private static string FormatRfc822Date(DateTimeOffset date)
    {
        return date.ToString("ddd, dd MMM yyyy HH:mm:ss zzz", CultureInfo.InvariantCulture);
    }
}
