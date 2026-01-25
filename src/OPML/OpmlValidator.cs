using System.Collections.Immutable;
using System.Text.RegularExpressions;

namespace Rocket.OPML;

/// <summary>
/// Internal validator for OPML documents.
/// </summary>
internal static partial class OpmlValidator
{
    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled)]
    private static partial Regex EmailRegex();

    public static ValidationResult Validate(OpmlDocument document)
    {
        var diagnostics = ImmutableList<ValidationDiagnostic>.Empty.ToBuilder();

        // Validate head
        ValidateHead(document.Head, diagnostics);

        // Validate body
        ValidateBody(document.Body, diagnostics);

        return new ValidationResult(diagnostics.ToImmutable());
    }

    private static void ValidateHead(Head head, ImmutableList<ValidationDiagnostic>.Builder diagnostics)
    {
        if (head.OwnerInfo.Email is not null && !IsValidEmail(head.OwnerInfo.Email))
        {
            diagnostics.Add(ValidationDiagnostic.Warning(
                ValidationErrorCode.InvalidEmail,
                $"Invalid email format: {head.OwnerInfo.Email}",
                "head/ownerEmail"));
        }
    }

    private static void ValidateBody(Body body, ImmutableList<ValidationDiagnostic>.Builder diagnostics)
    {
        if (body.Outlines.Count == 0)
        {
            diagnostics.Add(ValidationDiagnostic.Warning(
                ValidationErrorCode.EmptyDocument,
                "Document contains no outlines",
                "body"));
        }

        var index = 0;
        foreach (var outline in body.Outlines)
        {
            ValidateOutline(outline, $"body/outline[{index}]", diagnostics);
            index++;
        }
    }

    private static void ValidateOutline(Outline outline, string path, ImmutableList<ValidationDiagnostic>.Builder diagnostics)
    {
        // Check required text attribute
        if (string.IsNullOrEmpty(outline.Text))
        {
            diagnostics.Add(ValidationDiagnostic.Error(
                ValidationErrorCode.OutlineMissingText,
                "Outline is missing required 'text' attribute",
                path));
        }

        // Type-specific validation
        if (string.Equals(outline.Type, "rss", StringComparison.OrdinalIgnoreCase))
        {
            if (outline.XmlUrl is null)
            {
                diagnostics.Add(ValidationDiagnostic.Error(
                    ValidationErrorCode.RssOutlineMissingXmlUrl,
                    "RSS outline is missing required 'xmlUrl' attribute",
                    path));
            }
            else if (!outline.XmlUrl.IsValid)
            {
                diagnostics.Add(ValidationDiagnostic.Warning(
                    ValidationErrorCode.InvalidUrl,
                    $"Invalid xmlUrl: {outline.XmlUrl.Original}",
                    path));
            }
        }
        else if (string.Equals(outline.Type, "include", StringComparison.OrdinalIgnoreCase))
        {
            if (outline.Url is null)
            {
                diagnostics.Add(ValidationDiagnostic.Error(
                    ValidationErrorCode.IncludeOutlineMissingUrl,
                    "Include outline is missing required 'url' attribute",
                    path));
            }
            else if (!outline.Url.IsValid)
            {
                diagnostics.Add(ValidationDiagnostic.Warning(
                    ValidationErrorCode.InvalidUrl,
                    $"Invalid url: {outline.Url.Original}",
                    path));
            }
        }
        else if (string.Equals(outline.Type, "link", StringComparison.OrdinalIgnoreCase))
        {
            if (outline.Url is null)
            {
                diagnostics.Add(ValidationDiagnostic.Error(
                    ValidationErrorCode.LinkOutlineMissingUrl,
                    "Link outline is missing required 'url' attribute",
                    path));
            }
            else if (!outline.Url.IsValid)
            {
                diagnostics.Add(ValidationDiagnostic.Warning(
                    ValidationErrorCode.InvalidUrl,
                    $"Invalid url: {outline.Url.Original}",
                    path));
            }
        }

        // Validate htmlUrl if present
        if (outline.HtmlUrl is not null && !outline.HtmlUrl.IsValid)
        {
            diagnostics.Add(ValidationDiagnostic.Warning(
                ValidationErrorCode.InvalidUrl,
                $"Invalid htmlUrl: {outline.HtmlUrl.Original}",
                path));
        }

        // Validate children
        var index = 0;
        foreach (var child in outline.Children)
        {
            ValidateOutline(child, $"{path}/outline[{index}]", diagnostics);
            index++;
        }
    }

    private static bool IsValidEmail(string email)
    {
        return EmailRegex().IsMatch(email);
    }
}
