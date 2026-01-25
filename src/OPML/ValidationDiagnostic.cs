namespace Rocket.OPML;

/// <summary>
/// Diagnostic message from OPML validation operations.
/// </summary>
/// <param name="Code">The structured error code.</param>
/// <param name="Severity">The severity level of the diagnostic.</param>
/// <param name="Message">Human-readable description of the issue.</param>
/// <param name="Path">Optional path to the element with the issue.</param>
public sealed record ValidationDiagnostic(
    ValidationErrorCode Code,
    DiagnosticSeverity Severity,
    string Message,
    string? Path = null) : Diagnostic(Severity, Message, Path)
{
    /// <summary>Creates an error diagnostic.</summary>
    public static ValidationDiagnostic Error(ValidationErrorCode code, string message, string? path = null) =>
        new(code, DiagnosticSeverity.Error, message, path);

    /// <summary>Creates a warning diagnostic.</summary>
    public static ValidationDiagnostic Warning(ValidationErrorCode code, string message, string? path = null) =>
        new(code, DiagnosticSeverity.Warning, message, path);

    /// <summary>Creates an info diagnostic.</summary>
    public static ValidationDiagnostic Info(ValidationErrorCode code, string message, string? path = null) =>
        new(code, DiagnosticSeverity.Info, message, path);
}
