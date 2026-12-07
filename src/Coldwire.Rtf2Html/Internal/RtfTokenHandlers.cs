namespace Coldwire.Rtf2Html.Internal;

internal sealed class RtfGroupStartHandler : IRtfTokenHandler
{
    public void Handle(RtfParserContext context, RtfToken token)
    {
        context.DrainStreamDiagnostics();
        var groupStart = (RtfGroupStartToken)token;
        context.FlushPendingHexBytes(groupStart.SourceOffset);
        context.FlushPendingUnicode(groupStart.SourceOffset);

        if (context.Scopes.Count > 256)
        {
            throw new RtfLimitException("La limite temporaire de 256 niveaux de groupes a été dépassée.");
        }

        context.PushScope();
    }
}
internal sealed class RtfGroupEndHandler : IRtfTokenHandler
{
    public void Handle(RtfParserContext context, RtfToken token)
    {
        context.DrainStreamDiagnostics();
        var groupEnd = (RtfGroupEndToken)token;
        context.FlushPendingHexBytes(groupEnd.SourceOffset);
        context.FlushPendingUnicode(groupEnd.SourceOffset);

        context.PopScope();
    }
}

/// <summary>
/// Contient le nom de tous les mots de contrôle RTF connus.
/// </summary>
internal static class RtfControlWords
{
    public const string Rtf = "rtf";

    public const string Ansi = "ansi";

    public const string Ansicpg = "ansicpg";

    public const string Cpg = "cpg";

    public const string Uc = "uc";

    public const string U = "u";

    public const string Bin = "bin";

    public const string Fonttbl = "fonttbl";

    public const string F = "f";

    public const string Deff = "deff";

    public const string Par = "par";

    public const string Pard = "pard";

    public const string Plain = "plain";

    public const string Unknown = "unknown";

    public static readonly HashSet<string> KnownControlWords = new(StringComparer.OrdinalIgnoreCase)
    {
        Rtf,
        Ansi,
        Ansicpg,
        Cpg,
        Uc,
        U,
        Bin,
        Fonttbl,
        F,
        Deff,
        Par,
        Pard,
        Plain,
        Unknown
    };
}

internal sealed class RtfControlWordHandler : IRtfTokenHandler
{
    public void Handle(RtfParserContext context, RtfToken token)
    {
        context.DrainStreamDiagnostics();
        var controlWord = (RtfControlWordToken)token;
        context.FlushPendingHexBytes(controlWord.SourceOffset);

        if (!string.Equals(controlWord.Name, RtfControlWords.U, StringComparison.OrdinalIgnoreCase))
        {
            context.FlushPendingUnicode(controlWord.SourceOffset);
        }

        if (string.Equals(controlWord.Name, RtfControlWords.Fonttbl, StringComparison.OrdinalIgnoreCase))
        {
            context.Scopes.Peek().IsIgnored = true;
        }

        if (string.Equals(controlWord.Name, RtfControlWords.Unknown, StringComparison.OrdinalIgnoreCase))
        {
            context.Scopes.Peek().IsIgnored = true;
            context.AddDiagnostic(
                RtfDiagnosticSeverity.Warning, RtfDiagnosticCode.UnsupportedConstruction,
                "Constructeur RTF ignoré.", "Le groupe associé est ignoré.",
                RtfDiagnosticConstruction.ControlWord, controlWord.SourceOffset);
        }

        if (string.Equals(controlWord.Name, RtfControlWords.Uc, StringComparison.OrdinalIgnoreCase) && controlWord.Value.HasValue && controlWord.Value.Value >= 0)
        {
            context.SetUnicodeFallbackCount(controlWord.Value.Value);
        }

        if ((string.Equals(controlWord.Name, RtfControlWords.Ansicpg, StringComparison.OrdinalIgnoreCase) || string.Equals(controlWord.Name, RtfControlWords.Cpg, StringComparison.OrdinalIgnoreCase))
            && controlWord.Value.HasValue)
        {
            context.ChangeEncoding(controlWord.Value.Value, controlWord.SourceOffset);
        }

        if (string.Equals(controlWord.Name, RtfControlWords.Bin, StringComparison.OrdinalIgnoreCase) && controlWord.Value.HasValue && controlWord.Value.Value < 0)
        {
            context.AddDiagnostic(
                RtfDiagnosticSeverity.Error, RtfDiagnosticCode.TextDegradation,
                "Longueur de payload RTF négative.", "Le contrôle est ignoré.",
                RtfDiagnosticConstruction.Binary, controlWord.SourceOffset);
        }

        if (string.Equals(controlWord.Name, RtfControlWords.U, StringComparison.OrdinalIgnoreCase) && controlWord.Value.HasValue)
        {
            context.AddUnicodeValue(controlWord.Value.Value, controlWord.SourceOffset);
        }

        if (!string.Equals(controlWord.Name, RtfControlWords.Bin, StringComparison.OrdinalIgnoreCase) || !controlWord.Value.HasValue)
        {
            if (!RtfControlWords.KnownControlWords.Contains(controlWord.Name))
            {
                context.AddDiagnostic(
                    RtfDiagnosticSeverity.Warning, RtfDiagnosticCode.UnsupportedConstruction,
                    $"Control word RTF non pris en charge : {controlWord.Name}", "Le control word est ignoré.",
                    RtfDiagnosticConstruction.ControlWord, controlWord.SourceOffset);
            }
        }
    }
}

internal sealed class RtfControlSymbolHandler : IRtfTokenHandler
{
    public void Handle(RtfParserContext context, RtfToken token)
    {
        context.DrainStreamDiagnostics();
        var controlSymbol = (RtfControlSymbolToken)token;
        context.FlushPendingUnicode(controlSymbol.SourceOffset);

        if (controlSymbol.Symbol != '\'')
        {
            context.FlushPendingHexBytes(controlSymbol.SourceOffset);
        }

        if (controlSymbol.Symbol == '\'' && !controlSymbol.HexValue.HasValue)
        {
            context.AddDiagnostic(
                RtfDiagnosticSeverity.Error, RtfDiagnosticCode.TextDegradation,
                "Séquence hexadécimale RTF invalide ou tronquée.", "La séquence est ignorée.",
                RtfDiagnosticConstruction.ControlSymbol, controlSymbol.SourceOffset);
        }

        if (controlSymbol.Symbol == '*')
        {
            context.Scopes.Peek().IsIgnored = true;
        }

        if (controlSymbol.HexValue.HasValue && !context.IsCurrentScopeIgnored)
        {
            context.AddHexByte((byte)controlSymbol.HexValue.Value);
        }
    }
}

internal sealed class RtfTextHandler : IRtfTokenHandler
{
    public void Handle(RtfParserContext context, RtfToken token)
    {
        context.DrainStreamDiagnostics();
        var text = (RtfTextToken)token;
        context.FlushPendingHexBytes(text.SourceOffset);

        if (context.IsCurrentScopeIgnored)
        {
            context.FlushPendingUnicode(text.SourceOffset);
            return;
        }

        context.ConsumeTextFallback(text.Text, text.SourceOffset);
    }
}

internal sealed class RtfBinaryHandler : IRtfTokenHandler
{
    public void Handle(RtfParserContext context, RtfToken token)
    {
        context.DrainStreamDiagnostics();
        var binary = (RtfBinaryToken)token;
        context.AddDiagnostic(
            RtfDiagnosticSeverity.Warning, RtfDiagnosticCode.UnsupportedConstruction,
            "Payload RTF binaire omis.", "Le payload n'est pas ajouté au texte visible.",
            RtfDiagnosticConstruction.Binary, binary.SourceOffset);
    }
}
