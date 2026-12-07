namespace Coldwire.Rtf2Html.Internal;

/// <summary>
/// Reconstruit le document visible minimal et transforme les anomalies locales en diagnostics.
/// </summary>
internal static class RtfParser
{
    internal static RtfDocument Parse(RtfSource source)
    {
        return Parse(source, new HashSet<RtfDiagnosticCode>());
    }

    internal static RtfDocument Parse(
        RtfSource source,
        ISet<RtfDiagnosticCode> strictCodes)
    {
        if (source is null)
        {
            throw new ArgumentNullException(nameof(source));
        }
        if (strictCodes is null)
        {
            throw new ArgumentNullException(nameof(strictCodes));
        }

        var lexer = new RtfLexer(source);
        var context = new RtfParserContext(source, strictCodes);
        var registry = new RtfTokenHandlerRegistry();
        var controlWordHandler = new RtfControlWordHandler();
        var controlSymbolHandler = new RtfControlSymbolHandler();

        foreach (var name in new[]
        {
            "rtf",
            "ansi",
            "ansicpg",
            "cpg",
            "uc",
            "u",
            "bin",
            "fonttbl",
            "f",
            "deff",
            "par",
            "pard",
            "plain",
            "unknown"
        })
        {
            registry.RegisterControlWord(name, controlWordHandler);
        }

        registry.RegisterControlSymbol('\'', controlSymbolHandler);
        registry.RegisterControlSymbol('*', controlSymbolHandler);
        registry.RegisterTokenKind(RtfTokenKind.ControlWord, controlWordHandler);
        registry.RegisterTokenKind(RtfTokenKind.ControlSymbol, controlSymbolHandler);
        registry.RegisterTokenKind(RtfTokenKind.GroupStart, new RtfGroupStartHandler());
        registry.RegisterTokenKind(RtfTokenKind.GroupEnd, new RtfGroupEndHandler());
        registry.RegisterTokenKind(RtfTokenKind.Text, new RtfTextHandler());
        registry.RegisterTokenKind(RtfTokenKind.Binary, new RtfBinaryHandler());

        foreach (var token in lexer.ReadAll())
        {
            registry.Resolve(token).Handle(context, token);
        }
        context.FinalizeDocument();
        return context.Document;
    }
}
