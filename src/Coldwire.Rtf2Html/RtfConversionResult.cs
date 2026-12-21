namespace Coldwire.Rtf2Html;

/// <summary>
/// Fragment HTML produit et diagnostics de toute la conversion.
/// </summary>
public sealed class RtfConversionResult
{
    internal RtfConversionResult(string html, IReadOnlyList<RtfDiagnostic> diagnostics)
    {
        Html = html;
        Diagnostics = diagnostics;
    }

    /// <summary>Fragment HTML, sans wrapper.</summary>
    public string Html { get; }

    /// <summary>Dégradations constatées, dans l'ordre de lecture.</summary>
    public IReadOnlyList<RtfDiagnostic> Diagnostics { get; }
}
