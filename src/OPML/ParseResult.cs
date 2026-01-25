using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;

namespace Rocket.OPML;

/// <summary>
/// Result of parsing an OPML document.
/// </summary>
/// <typeparam name="T">The type of the parsed document.</typeparam>
[SuppressMessage("Design", "CA1000:Do not declare static members on generic types", Justification = "Factory methods for Result pattern")]
public sealed record ParseResult<T>(
    T? Document,
    ImmutableList<ParseDiagnostic> Diagnostics) where T : class
{
    /// <summary>
    /// Gets a value indicating whether parsing succeeded (document is available).
    /// </summary>
    public bool IsSuccess => Document is not null;

    /// <summary>
    /// Gets only the error diagnostics.
    /// </summary>
    public IEnumerable<ParseDiagnostic> Errors =>
        Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error);

    /// <summary>
    /// Gets only the warning diagnostics.
    /// </summary>
    public IEnumerable<ParseDiagnostic> Warnings =>
        Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Warning);

    /// <summary>
    /// Creates a successful result with no diagnostics.
    /// </summary>
    public static ParseResult<T> Success(T document) =>
        new(document, ImmutableList<ParseDiagnostic>.Empty);

    /// <summary>
    /// Creates a successful result with warnings.
    /// </summary>
    public static ParseResult<T> Success(T document, ImmutableList<ParseDiagnostic> diagnostics) =>
        new(document, diagnostics);

    /// <summary>
    /// Creates a failed result.
    /// </summary>
    public static ParseResult<T> Failure(ImmutableList<ParseDiagnostic> diagnostics) =>
        new(null, diagnostics);

    /// <summary>
    /// Creates a failed result with a single error.
    /// </summary>
    public static ParseResult<T> Failure(ParseErrorCode code, string message) =>
        new(null, [ParseDiagnostic.Error(code, message)]);
}
