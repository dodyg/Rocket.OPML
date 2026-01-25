namespace Rocket.OPML;

/// <summary>
/// Diagnostic message from OPML parsing operations.
/// </summary>
/// <param name="Code">The structured error code.</param>
/// <param name="Severity">The severity level of the diagnostic.</param>
/// <param name="Message">Human-readable description of the issue.</param>
/// <param name="Path">Optional path to the element with the issue.</param>
/// <param name="LineNumber">Optional line number in the source XML.</param>
/// <param name="LinePosition">Optional column position in the source XML.</param>
public sealed record ParseDiagnostic(
    ParseErrorCode Code,
    DiagnosticSeverity Severity,
    string Message,
    string? Path = null,
    int? LineNumber = null,
    int? LinePosition = null) : Diagnostic(Severity, Message, Path)
{
    /// <summary>Creates an error diagnostic.</summary>
    public static ParseDiagnostic Error(ParseErrorCode code, string message, string? path = null, int? line = null, int? position = null) =>
        new(code, DiagnosticSeverity.Error, message, path, line, position);

    /// <summary>Creates a warning diagnostic.</summary>
    public static ParseDiagnostic Warning(ParseErrorCode code, string message, string? path = null, int? line = null, int? position = null) =>
        new(code, DiagnosticSeverity.Warning, message, path, line, position);

    /// <summary>Creates an info diagnostic.</summary>
    public static ParseDiagnostic Info(ParseErrorCode code, string message, string? path = null, int? line = null, int? position = null) =>
        new(code, DiagnosticSeverity.Info, message, path, line, position);
}
