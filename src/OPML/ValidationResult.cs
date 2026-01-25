using System.Collections.Immutable;

namespace Rocket.OPML;

/// <summary>
/// Result of validating an OPML document.
/// </summary>
public sealed record ValidationResult(ImmutableList<ValidationDiagnostic> Diagnostics)
{
    /// <summary>
    /// Gets a value indicating whether the document is valid (no errors).
    /// </summary>
    public bool IsValid => !Diagnostics.Any(d => d.Severity == DiagnosticSeverity.Error);

    /// <summary>
    /// Gets only the error diagnostics.
    /// </summary>
    public IEnumerable<ValidationDiagnostic> Errors =>
        Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error);

    /// <summary>
    /// Gets only the warning diagnostics.
    /// </summary>
    public IEnumerable<ValidationDiagnostic> Warnings =>
        Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Warning);

    /// <summary>
    /// A valid result with no diagnostics.
    /// </summary>
    public static ValidationResult Valid { get; } = new(ImmutableList<ValidationDiagnostic>.Empty);
}
