namespace Coldwire.Rtf2Html.Internal;

/// <summary>
/// Fragment HTML produit et diagnostics de toute la conversion.
/// </summary>
internal sealed class RtfConversionResult
{
    internal RtfConversionResult(string html, IReadOnlyList<RtfDiagnostic> diagnostics)
    {
        Html = html;
        Diagnostics = diagnostics;
    }

    internal string Html { get; }

    internal IReadOnlyList<RtfDiagnostic> Diagnostics { get; }
}

/// <summary>
/// Façade interne RTF vers fragment HTML. Les sources fournies restent ouvertes.
/// </summary>
internal static class RtfHtmlConverter
{
    internal static RtfConversionResult Convert(string rtf) => Convert(new RtfSource(rtf));

    internal static RtfConversionResult Convert(TextReader reader) => Convert(new RtfSource(reader));

    internal static RtfConversionResult Convert(Stream stream) => Convert(new RtfSource(stream));

    private static RtfConversionResult Convert(RtfSource source)
    {
        var document = RtfParser.Parse(source);
        var rendered = new HtmlSemanticRenderer(new DirectHtmlFragmentWriter(TextWriter.Null)).Render(document.Content);

        // Le parser filtre déjà ce que le writer refuserait ; tout diagnostic restant est conservé.
        var diagnostics = document.Diagnostics.Concat(rendered.Diagnostics.Select(diagnostic => new RtfDiagnostic(
            diagnostic.Severity == HtmlDiagnosticSeverity.Error ? RtfDiagnosticSeverity.Error : RtfDiagnosticSeverity.Warning,
            RtfDiagnosticCode.TextDegradation,
            diagnostic.Message,
            diagnostic.Action,
            RtfDiagnosticConstruction.Text,
            diagnostic.SourceOffset)));

        return new RtfConversionResult(rendered.Html, diagnostics.ToArray());
    }
}
