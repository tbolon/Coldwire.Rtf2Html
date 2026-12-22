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

    public const string Fcharset = "fcharset";

    public const string Generator = "generator";

    public const string Colortbl = "colortbl";

    public const string Stylesheet = "stylesheet";

    public const string Info = "info";

    public const string Pict = "pict";

    /// <summary>Mots de contrôle qui représentent eux-mêmes un texte visible.</summary>
    public static readonly Dictionary<string, string> TextControlWords = new(StringComparer.OrdinalIgnoreCase)
    {
        ["tab"] = "\t",
        ["cell"] = "\t",
        ["nestcell"] = "\t",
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
        ["zwj"] = "\u200D",
        ["zwnj"] = "\u200C",
        ["ltrmark"] = "\u200E",
        ["rtlmark"] = "\u200F",
    };

    public const string Line = "line";

    /// <summary>Mots de contrôle affichés comme un saut de ligne.</summary>
    public static readonly HashSet<string> LineBreakControlWords = new(StringComparer.OrdinalIgnoreCase)
    {
        Line,
        "row",
        "nestrow",
        "column",
        "softline"
    };

    /// <summary>Pages de code désignées par un mot de contrôle sans valeur.</summary>
    public static readonly Dictionary<string, int> CharacterSetControlWords = new(StringComparer.OrdinalIgnoreCase)
    {
        ["pc"] = 437,
        ["pca"] = 850,
        ["mac"] = 10000,
    };

    /// <summary>Mise en page sans effet sur le texte, ignorée sans diagnostic.</summary>
    public static readonly HashSet<string> SilentControlWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "viewkind", "viewscale", "nouicompat", "deflang", "deflangfe", "deftab",
        "lang", "langfe", "langnp", "langfenp", "noproof",
        "fs", "kerning", "expnd", "expndtw",
        "sa", "sb", "sl", "slmult", "widctlpar", "nowidctlpar", "wrapdefault",
        "ltrpar", "ltrch", "ql",
        "paperw", "paperh", "margl", "margr", "margt", "margb",
        Generator
    };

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
        Info,
        "listtable",
        "listoverridetable",
        "mmathPr"
    };

    /// <summary>Descripteur de puce native : un seul diagnostic, son contenu est redondant avec <c>\pntext</c>.</summary>
    public const string Pn = "pn";

    /// <summary>
    /// Mise en forme ou structure non rendue dont le texte visible est conservé : diagnostic informatif.
    /// Un contrôle à valeur 0 est une remise à l'état par défaut et reste silencieux.
    /// </summary>
    public static readonly HashSet<string> IgnoredFormattingControlWords = new(StringComparer.OrdinalIgnoreCase)
    {
        // Caractères
        "cf", "cb", "cbpat", "highlight", "strike", "strikedl", "super", "sub", "nosupersub", "up", "dn",
        "caps", "scaps", "outl", "shad", "embo", "impr", "cs", "cchs", "charscalex", "rtlch", "fbidis", "rtlpar", "rtldoc",
        "ulw", "uld", "uldb", "ulth", "ulc",
        // Paragraphes
        "qc", "qj", "qr", "qd", "li", "fi", "ri", "lin", "rin", "tx", "tqr", "tqc", "tqdec", "tldot", "tlhyph", "tlul",
        "keep", "keepn", "pagebb", "outlinelevel", "shading", "s", "ls", "ilvl", "box", "brsp",
        // Listes natives
        "pntext", "listtext",
        // Tableaux
        "intbl", "itap", "trowd", "trleft", "trgaph", "trrh", "trqc", "trql", "trqr", "trautofit", "trhdr", "trkeep",
        "cellx", "clvertalc", "clvertalt", "clvertalb", "clmgf", "clmrg", "clvmgf", "clvmrg", "cltxlrtb", "clcbpat", "clshdng",
        "irow", "irowband", "lastrow", "nonesttables",
        // Bordures et marges de tableau : liste explicite, un mot inconnu de ces familles reste un Warning
        "brdrt", "brdrb", "brdrl", "brdrr", "brdrbtw", "brdrbar", "brdrs", "brdrth", "brdrsh", "brdrdb", "brdrdot", "brdrdash",
        "brdrdashsm", "brdrhair", "brdrinset", "brdroutset", "brdrtriple", "brdrnil", "brdrw", "brdrcf",
        "clbrdrt", "clbrdrb", "clbrdrl", "clbrdrr", "trbrdrt", "trbrdrb", "trbrdrl", "trbrdrr", "trbrdrh", "trbrdrv",
        "trpaddl", "trpaddt", "trpaddb", "trpaddr", "trpaddfl", "trpaddft", "trpaddfb", "trpaddfr",
        "trspdl", "trspdt", "trspdb", "trspdr", "trspdfl", "trspdft", "trspdfb", "trspdfr",
        // Champs (liens) : seul le résultat est visible
        "field", "fldinst", "fldrslt", "fldlock", "fldedit",
        Pn
    };

    public static bool IsIgnoredFormatting(string name) => IgnoredFormattingControlWords.Contains(name);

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
        "row",
        "nestrow",
        "column",
        "softline",
        "nestcell",
        "pc",
        "pca",
        "mac",
        Fcharset,
        "sect",
        "page",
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
        "zwj",
        "zwnj",
        "ltrmark",
        "rtlmark",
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
        Plain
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

        if (controlWord.HasOversizedValue)
        {
            context.AddDiagnostic(
                RtfDiagnosticSeverity.Warning, RtfDiagnosticCode.UnsupportedConstruction,
                $"Valeur numérique RTF trop grande : {controlWord.Name}", "Le control word est ignoré.",
                RtfDiagnosticConstruction.ControlWord, controlWord.SourceOffset);
            return;
        }

        if (ApplyFont(context, controlWord))
        {
            return;
        }

        if (RtfControlWords.MetadataTables.Contains(controlWord.Name))
        {
            context.Scopes.Peek().IsIgnored = true;
            context.Scopes.Peek().IsMetadata = true;
        }

        if (string.Equals(controlWord.Name, RtfControlWords.Fonttbl, StringComparison.OrdinalIgnoreCase))
        {
            context.Scopes.Peek().IsFontTable = true;
        }

        if (string.Equals(controlWord.Name, RtfControlWords.Pict, StringComparison.OrdinalIgnoreCase))
        {
            context.Scopes.Peek().IsIgnored = true;

            // Les propriétés de l'image sont couvertes par le diagnostic de l'image.
            context.Scopes.Peek().IsMetadata = true;
            context.AddDiagnostic(
                RtfDiagnosticSeverity.Warning, RtfDiagnosticCode.UnsupportedConstruction,
                "Image RTF omise.", "Les données de l'image ne sont pas ajoutées au texte visible.",
                RtfDiagnosticConstruction.ControlWord, controlWord.SourceOffset);
        }

        // Le générateur n'est silencieux que dans sa destination ignorée.
        if (context.IsCurrentScopeIgnored && string.Equals(controlWord.Name, RtfControlWords.Generator, StringComparison.OrdinalIgnoreCase))
        {
            context.Scopes.Peek().IsMetadata = true;
        }

        ApplyCharacterStyle(context, controlWord);

        if (RtfControlWords.CharacterSetControlWords.TryGetValue(controlWord.Name, out var codePage))
        {
            context.ChangeEncoding(codePage, controlWord.SourceOffset);
        }

        if (RtfControlWords.ParagraphEndControlWords.Contains(controlWord.Name))
        {
            context.EndParagraph();
        }
        else if (RtfControlWords.LineBreakControlWords.Contains(controlWord.Name))
        {
            context.AppendLineBreak();
        }
        else if (RtfControlWords.TextControlWords.TryGetValue(controlWord.Name, out var text))
        {
            context.AppendText(text);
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

        // Un texte déjà décodé n'a plus les octets du payload : la suite reste du RTF ordinaire.
        if (string.Equals(controlWord.Name, RtfControlWords.Bin, StringComparison.OrdinalIgnoreCase) && controlWord.Value >= 0
            && context.Source.Reader is not RtfStreamReader)
        {
            context.AddDiagnostic(
                RtfDiagnosticSeverity.Warning, RtfDiagnosticCode.UnsupportedConstruction,
                "Payload RTF binaire impossible à lire depuis du texte.", "Le control word est ignoré.",
                RtfDiagnosticConstruction.Binary, controlWord.SourceOffset);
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
            if (!context.Scopes.Peek().IsMetadata && !RtfControlWords.KnownControlWords.Contains(controlWord.Name)
                && !RtfControlWords.SilentControlWords.Contains(controlWord.Name))
            {
                if (RtfControlWords.IsIgnoredFormatting(controlWord.Name))
                {
                    if (controlWord.Value != 0)
                    {
                        context.AddDiagnostic(
                            RtfDiagnosticSeverity.Info, RtfDiagnosticCode.IgnoredFormatting,
                            $"Mise en forme RTF ignorée : {controlWord.Name}", "Le texte est conservé.",
                            RtfDiagnosticConstruction.ControlWord, controlWord.SourceOffset);
                    }

                    if (string.Equals(controlWord.Name, RtfControlWords.Pn, StringComparison.OrdinalIgnoreCase))
                    {
                        context.Scopes.Peek().IsMetadata = true;
                    }

                    return;
                }

                context.AddDiagnostic(
                    RtfDiagnosticSeverity.Warning, RtfDiagnosticCode.UnsupportedConstruction,
                    $"Control word RTF non pris en charge : {controlWord.Name}", "Le control word est ignoré.",
                    RtfDiagnosticConstruction.ControlWord, controlWord.SourceOffset);
            }
        }
    }

    /// <summary>Suit les polices ; retourne true lorsque le mot de contrôle est entièrement traité.</summary>
    private static bool ApplyFont(RtfParserContext context, RtfControlWordToken controlWord)
    {
        var scope = context.Scopes.Peek();
        var name = controlWord.Name.ToLowerInvariant();
        if (controlWord.Value is not int value)
        {
            return false;
        }

        switch (name)
        {
            case RtfControlWords.Deff:
                context.DefaultFont = value;
                return true;
            case RtfControlWords.F when !scope.IsFontTable:
                scope.Font = value;
                return true;
            case RtfControlWords.F:
                context.DeclaredFont = value;
                context.Fonts[value] = new RtfFont();
                return true;
            case RtfControlWords.Fcharset when scope.IsFontTable:
            case RtfControlWords.Cpg when scope.IsFontTable:
                if (context.DeclaredFont is int font)
                {
                    if (name == RtfControlWords.Cpg)
                    {
                        context.Fonts[font].CodePage = value;
                    }
                    else
                    {
                        context.Fonts[font].Charset = value;
                    }
                }

                return true;
            default:
                return false;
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
                context.Scopes.Peek().Font = null;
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
        // Le second octet d'un caractère asiatique peut être écrit comme un symbole échappé.
        if (controlSymbol.Symbol is '{' or '}' or '\\' && context.HasDanglingLeadByte)
        {
            context.AddHexByte((byte)controlSymbol.Symbol);
            return;
        }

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

        // Il peut aussi être écrit comme une lettre ASCII ordinaire.
        if (value[0] is >= (char)0x40 and <= (char)0x7E && context.HasDanglingLeadByte)
        {
            context.AddHexByte((byte)value[0]);
            value = value.Substring(1);
            if (value.Length == 0)
            {
                return;
            }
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
