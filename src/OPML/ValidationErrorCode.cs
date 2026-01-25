namespace Rocket.OPML;

/// <summary>
/// Error codes for OPML document validation.
/// </summary>
public enum ValidationErrorCode
{
    /// <summary>No error.</summary>
    None = 0,

    // Document level errors (2000-2099)
    /// <summary>Document has no outlines.</summary>
    EmptyDocument = 2000,

    // Head validation errors (2100-2199)
    /// <summary>Title is empty or whitespace.</summary>
    EmptyTitle = 2100,
    /// <summary>Owner email is malformed.</summary>
    InvalidEmail = 2101,
    /// <summary>Owner ID is not a valid URL.</summary>
    InvalidOwnerId = 2102,
    /// <summary>DateCreated is in the future.</summary>
    FutureDateCreated = 2103,
    /// <summary>DateModified is before DateCreated.</summary>
    ModifiedBeforeCreated = 2104,

    // Outline validation errors (2200-2299)
    /// <summary>Outline text is empty or whitespace.</summary>
    OutlineMissingText = 2200,
    /// <summary>RSS outline missing xmlUrl attribute.</summary>
    RssOutlineMissingXmlUrl = 2201,
    /// <summary>Link outline missing URL attribute.</summary>
    LinkOutlineMissingUrl = 2202,
    /// <summary>Include outline missing URL attribute.</summary>
    IncludeOutlineMissingUrl = 2203,
    /// <summary>Circular include reference detected.</summary>
    CircularInclude = 2204,

    // URL validation errors (2300-2399)
    /// <summary>URL uses unsupported scheme.</summary>
    UnsupportedUrlScheme = 2300,
    /// <summary>URL is malformed.</summary>
    InvalidUrl = 2301,
}
