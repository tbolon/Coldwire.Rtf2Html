namespace Coldwire.Rtf2Html.Internal;

internal sealed class RtfGroupStartHandler : IRtfTokenHandler
{
    public void Handle(RtfParserContext context, RtfToken token)
    {
        context.DrainStreamDiagnostics();
        var groupStart = (RtfGroupStartToken)token;
        context.FlushPendingHexBytes(groupStart.SourceOffset);
        context.FlushPendingUnicode(groupStart.SourceOffset);
        context.UnicodeFallback = 0;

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
        context.UnicodeFallback = 0;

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

    public const string Colortbl = "colortbl";

    public const string Stylesheet = "stylesheet";

    public const string Info = "info";

    public const string Pict = "pict";

    /// <summary>Mots de contrôle qui représentent eux-mêmes un texte visible.</summary>
    public static readonly Dictionary<string, string> TextControlWords = new(StringComparer.OrdinalIgnoreCase)
    {
        ["row"] = "\n",
        ["tab"] = "\t",
        ["cell"] = "\t",
        ["emdash"] = "\u2014",
        ["endash"] = "\u2013",
        ["emspace"] = "\u2003",
        ["enspace"] = "\u2002",
        ["qmspace"] = "\u2005",
        ["bullet"] = "\u2022",
        ["lquote"] = "\u2018",
        ["rquote"] = "\u2019",
        ["ldblquote"] = "\u201C",
        ["rdblquote"] = "\u201D",
    };

    public const string Line = "line";

    /// <summary>Mots de contrôle qui terminent le paragraphe courant.</summary>
    public static readonly HashSet<string> ParagraphEndControlWords = new(StringComparer.OrdinalIgnoreCase)
    {
        Par,
        "sect",
        "page"
    };

    /// <summary>Tables de métadonnées, ignorées sans diagnostic, contenu compris.</summary>
    public static readonly HashSet<string> MetadataTables = new(StringComparer.OrdinalIgnoreCase)
    {
        Fonttbl,
        Colortbl,
        Stylesheet,
        Info
    };

    public static readonly HashSet<string> KnownControlWords = new(StringComparer.OrdinalIgnoreCase)
    {
        Colortbl,
        Stylesheet,
        Info,
        Pict,
        "b",
        "i",
        "ul",
        "ulnone",
        Line,
        "sect",
        "page",
        "row",
        "tab",
        "cell",
        "emdash",
        "endash",
        "emspace",
        "enspace",
        "qmspace",
        "bullet",
        "lquote",
        "rquote",
        "ldblquote",
        "rdblquote",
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
            // Un mot de contrôle compte pour un caractère de substitution \ucN.
            if (context.TrySkipUnicodeFallback())
            {
                return;
            }

            context.FlushPendingUnicode(controlWord.SourceOffset);
        }

        if (RtfControlWords.MetadataTables.Contains(controlWord.Name))
        {
            context.Scopes.Peek().IsIgnored = true;
            context.Scopes.Peek().IsMetadata = true;
        }

        if (string.Equals(controlWord.Name, RtfControlWords.Pict, StringComparison.OrdinalIgnoreCase))
        {
            context.Scopes.Peek().IsIgnored = true;
            context.AddDiagnostic(
                RtfDiagnosticSeverity.Warning, RtfDiagnosticCode.UnsupportedConstruction,
                "Image RTF omise.", "Les données de l'image ne sont pas ajoutées au texte visible.",
                RtfDiagnosticConstruction.ControlWord, controlWord.SourceOffset);
        }

        ApplyCharacterStyle(context, controlWord);

        if (RtfControlWords.ParagraphEndControlWords.Contains(controlWord.Name))
        {
            context.EndParagraph();
        }
        else if (string.Equals(controlWord.Name, RtfControlWords.Line, StringComparison.OrdinalIgnoreCase))
        {
            context.AppendLineBreak();
        }
        else if (RtfControlWords.TextControlWords.TryGetValue(controlWord.Name, out var text))
        {
            context.AppendText(text);
        }

        if (string.Equals(controlWord.Name, RtfControlWords.Unknown, StringComparison.OrdinalIgnoreCase))
        {
            context.Scopes.Peek().IsIgnored = true;
            context.AddDiagnostic(
                RtfDiagnosticSeverity.Warning, RtfDiagnosticCode.UnsupportedConstruction,
                "Constructeur RTF ignoré.", "Le groupe associé est ignoré.",
                RtfDiagnosticConstruction.ControlWord, controlWord.SourceOffset);
        }

        if (string.Equals(controlWord.Name, RtfControlWords.Uc, StringComparison.OrdinalIgnoreCase) && controlWord.Value.HasValue)
        {
            if (controlWord.Value.Value is >= 0 and <= 32)
            {
                context.SetUnicodeFallbackCount(controlWord.Value.Value);
            }
            else
            {
                context.AddDiagnostic(
                    RtfDiagnosticSeverity.Error, RtfDiagnosticCode.TextDegradation,
                    "Nombre de caractères de substitution \\uc hors limites.", "La valeur précédente est conservée.",
                    RtfDiagnosticConstruction.Unicode, controlWord.SourceOffset);
            }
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
            if (!context.Scopes.Peek().IsMetadata && !RtfControlWords.KnownControlWords.Contains(controlWord.Name))
            {
                context.AddDiagnostic(
                    RtfDiagnosticSeverity.Warning, RtfDiagnosticCode.UnsupportedConstruction,
                    $"Control word RTF non pris en charge : {controlWord.Name}", "Le control word est ignoré.",
                    RtfDiagnosticConstruction.ControlWord, controlWord.SourceOffset);
            }
        }
    }

    private static void ApplyCharacterStyle(RtfParserContext context, RtfControlWordToken controlWord)
    {
        // Une valeur 0 désactive le style ; son absence l'active.
        var enabled = controlWord.Value != 0;
        switch (controlWord.Name.ToLowerInvariant())
        {
            case "b":
                context.SetCharacteristic(HtmlTextCharacteristics.Bold, enabled);
                break;
            case "i":
                context.SetCharacteristic(HtmlTextCharacteristics.Italic, enabled);
                break;
            case "ul":
                context.SetCharacteristic(HtmlTextCharacteristics.Underline, enabled);
                break;
            case "ulnone":
                context.SetCharacteristic(HtmlTextCharacteristics.Underline, false);
                break;
            case RtfControlWords.Plain:
                context.Scopes.Peek().Characteristics = HtmlTextCharacteristics.None;
                break;
        }
    }
}

internal sealed class RtfControlSymbolHandler : IRtfTokenHandler
{
    public void Handle(RtfParserContext context, RtfToken token)
    {
        context.DrainStreamDiagnostics();
        var controlSymbol = (RtfControlSymbolToken)token;
        if (controlSymbol.Symbol != '\'')
        {
            context.FlushPendingHexBytes(controlSymbol.SourceOffset);
        }

        // Un symbole ou une apostrophe hexadécimale compte pour un caractère de substitution \ucN.
        if (context.TrySkipUnicodeFallback())
        {
            return;
        }

        context.FlushPendingUnicode(controlSymbol.SourceOffset);

        if (controlSymbol.Symbol is '\r' or '\n')
        {
            context.EndParagraph();
        }

        var literal = controlSymbol.Symbol switch
        {
            '{' => "{",
            '}' => "}",
            '\\' => "\\",
            '~' => "\u00A0",
            '_' => "\u2011",
            '-' => "\u00AD",
            _ => null,
        };
        if (literal is not null)
        {
            context.AppendText(literal);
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

        // Les retours à la ligne et caractères nuls bruts appartiennent à la source RTF, pas au texte.
        var value = text.Text.Replace("\r", string.Empty).Replace("\n", string.Empty).Replace("\0", string.Empty);
        if (value.Length == 0)
        {
            return;
        }

        context.FlushPendingHexBytes(text.SourceOffset);

        if (context.IsCurrentScopeIgnored)
        {
            context.FlushPendingUnicode(text.SourceOffset);
            return;
        }

        context.ConsumeTextFallback(value, text.SourceOffset);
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
