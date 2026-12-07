namespace Coldwire.Rtf2Html.Internal;

internal enum HtmlDiagnosticSeverity
{
    Warning,
    Error,
}

internal enum HtmlDiagnosticCode
{
    UnsafeUri,
    UnsupportedTag,
    UnsupportedAttribute,
    UnsupportedStyle,
    InvalidTextCharacter,
    HtmlRawRejected,
    MalformedSemanticTree,
    ImageOmitted,
    FieldReplacementApplied,
}

internal enum HtmlDiagnosticConstruction
{
    Text,
    Attribute,
    Style,
    Uri,
    Tag,
    Image,
    Field,
    SemanticTree,
    RawHtml,
}

/// <summary>
/// Décrit une omission, un remplacement ou une structure sémantique invalide observée par le writer.
/// </summary>
internal sealed class HtmlDiagnostic
{
    internal HtmlDiagnostic(
        HtmlDiagnosticSeverity severity,
        HtmlDiagnosticCode code,
        string message,
        string action,
        HtmlDiagnosticConstruction construction,
        int? sourceOffset)
    {
        Severity = severity;
        Code = code;
        Message = message ?? throw new ArgumentNullException(nameof(message));
        Action = action ?? throw new ArgumentNullException(nameof(action));
        Construction = construction;
        SourceOffset = sourceOffset;
    }

    internal HtmlDiagnosticSeverity Severity { get; }
    internal HtmlDiagnosticCode Code { get; }
    internal string Message { get; }
    internal string Action { get; }
    internal HtmlDiagnosticConstruction Construction { get; }
    internal int? SourceOffset { get; }
}

/// <summary>
/// Contient le fragment HTML matérialisé et une copie en lecture seule de ses diagnostics.
/// </summary>
internal sealed class HtmlFragmentResult
{
    internal HtmlFragmentResult(string html, IReadOnlyList<HtmlDiagnostic> diagnostics)
    {
        Html = html ?? throw new ArgumentNullException(nameof(html));
        if (diagnostics is null)
        {
            throw new ArgumentNullException(nameof(diagnostics));
        }

        var copy = new HtmlDiagnostic[diagnostics.Count];
        for (var index = 0; index < diagnostics.Count; index++)
        {
            if (diagnostics[index] is null)
            {
                throw new ArgumentException("A diagnostic list cannot contain null elements.", nameof(diagnostics));
            }

            copy[index] = diagnostics[index];
        }

        Diagnostics = Array.AsReadOnly(copy);
    }

    internal string Html { get; }
    internal IReadOnlyList<HtmlDiagnostic> Diagnostics { get; }
}
