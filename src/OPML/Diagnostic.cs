namespace Rocket.OPML;

/// <summary>
/// Severity level for diagnostics.
/// </summary>
public enum DiagnosticSeverity
{
    /// <summary>Informational message.</summary>
    Info,
    /// <summary>Warning that doesn't prevent operation.</summary>
    Warning,
    /// <summary>Error that indicates a problem.</summary>
    Error,
}

/// <summary>
/// Base record for diagnostic messages during parsing and validation.
/// </summary>
/// <param name="Severity">The severity level of the diagnostic.</param>
/// <param name="Message">Human-readable description of the issue.</param>
/// <param name="Path">Optional path to the element with the issue (e.g., "body/outline[2]").</param>
public abstract record Diagnostic(
    DiagnosticSeverity Severity,
    string Message,
    string? Path = null);
