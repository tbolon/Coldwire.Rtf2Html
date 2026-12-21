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

    internal static RtfDocument Parse(RtfSource source, ISet<RtfDiagnosticCode> strictCodes)
    {
        if (source == null) throw new ArgumentNullException(nameof(source));
        if (strictCodes == null) throw new ArgumentNullException(nameof(strictCodes));

        var lexer = new RtfLexer(source);
        var context = new RtfParserContext(source, strictCodes);
        var registry = new RtfTokenHandlerRegistry();
        var controlWordHandler = new RtfControlWordHandler();
        var controlSymbolHandler = new RtfControlSymbolHandler();

        foreach (var name in RtfControlWords.KnownControlWords)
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

        var hasGroup = false;
        try
        {
            foreach (var token in lexer.ReadAll())
            {
                hasGroup |= token.Kind == RtfTokenKind.GroupStart;
                context.CurrentOffset = token.SourceOffset;
                registry.Resolve(token).Handle(context, token);
            }
        }
        catch (IOException exception)
        {
            throw new RtfIoException("La lecture de la source RTF a échoué.", exception);
        }

        if (!hasGroup)
        {
            throw new RtfParseException("La source ne contient aucun groupe RTF.");
        }

        context.FinalizeDocument();
        return context.Document;
    }
}
