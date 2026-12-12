namespace Rocket.OPML;

/// <summary>
/// Error codes for OPML parsing operations, grouped by category.
/// </summary>
public enum ParseErrorCode
{
    /// <summary>No error.</summary>
    None = 0,

    // Document structure errors (1000-1099)
    /// <summary>Missing root opml element.</summary>
    MissingOpmlElement = 1000,
    /// <summary>Missing version attribute on opml element.</summary>
    MissingVersion = 1001,
    /// <summary>Unsupported OPML version.</summary>
    UnsupportedVersion = 1002,
    /// <summary>Missing body element.</summary>
    MissingBody = 1003,
    /// <summary>Missing head element.</summary>
    MissingHead = 1004,
    /// <summary>The XML declaration specifies an unsupported encoding.</summary>
    UnsupportedEncoding = 1005,

    // Attribute errors (1100-1199)
    /// <summary>Missing required text attribute on outline.</summary>
    MissingTextAttribute = 1100,

    // Format errors (1200-1299)
    /// <summary>Malformed RFC 822 date.</summary>
    MalformedDate = 1200,
    /// <summary>Malformed URL.</summary>
    MalformedUrl = 1201,
    /// <summary>Malformed boolean value.</summary>
    MalformedBoolean = 1202,
    /// <summary>Malformed integer value.</summary>
    MalformedInteger = 1203,

    // Limits (1300-1399)
    /// <summary>Document exceeds maximum size limit.</summary>
    DocumentTooLarge = 1300,
    /// <summary>Outline nesting exceeds maximum depth.</summary>
    MaxDepthExceeded = 1301,
    /// <summary>String value exceeds maximum length.</summary>
    StringTooLong = 1302,
}
