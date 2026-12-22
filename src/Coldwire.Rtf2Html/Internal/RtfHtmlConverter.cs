namespace Coldwire.Rtf2Html.Internal;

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

        return new RtfConversionResult(rendered.Html, Array.AsReadOnly(GroupInformational(diagnostics).ToArray()));
    }

    /// <summary>Regroupe les diagnostics informatifs d'une même construction, à la place de la première occurrence.</summary>
    private static List<RtfDiagnostic> GroupInformational(IEnumerable<RtfDiagnostic> diagnostics)
    {
        var result = new List<RtfDiagnostic>();
        var firstIndex = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var diagnostic in diagnostics)
        {
            if (diagnostic.Severity != RtfDiagnosticSeverity.Info)
            {
                result.Add(diagnostic);
                continue;
            }

            var key = $"{diagnostic.Code}|{diagnostic.Construction}|{diagnostic.Message}";
            if (firstIndex.TryGetValue(key, out var index))
            {
                var first = result[index];
                result[index] = new RtfDiagnostic(
                    first.Severity, first.Code, first.Message, first.Action, first.Construction, first.SourceOffset, first.Occurrences + diagnostic.Occurrences);
            }
            else
            {
                firstIndex[key] = result.Count;
                result.Add(diagnostic);
            }
        }

        return result;
    }
}
