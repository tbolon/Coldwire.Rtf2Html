using System.Text;

namespace Coldwire.Rtf2Html.Internal;

/// <summary>
/// Reconstruit le document visible minimal et transforme les anomalies locales en diagnostics.
/// </summary>
/// <remarks>
/// Le parseur maintient une pile de groupes.
/// Cette pile distingue le texte visible des destinations ignorées comme les tables de polices.
/// Les anomalies récupérables ne doivent pas interrompre le texte suivant.
/// Les limites de profondeur et les erreurs globales restent des exceptions typées.
/// </remarks>
internal static class RtfParser
{
    private const int TemporaryDepthLimit = 256;
    private static readonly HashSet<string> KnownControlWords = new(StringComparer.OrdinalIgnoreCase)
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
    };

    /// <summary>
    /// Analyse une source RTF en conservant le texte récupérable et les anomalies locales.
    /// </summary>
    /// <param name="source">Source RTF non null à analyser.</param>
    /// <returns>Document interne contenant groupes, diagnostics et texte visible.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> est null.</exception>
    /// <exception cref="RtfLimitException">Une limite globale temporaire est dépassée.</exception>
    /// <exception cref="RtfParseException">Une anomalie globale empêche l'analyse de continuer.</exception>
    /// <remarks>
    /// La lecture s'arrête en erreur globale sans résultat partiel publié.
    /// Un groupe mal fermé conserve les données récupérables.
    /// Une page de code inconnue ou une construction ignorée ajoute un diagnostic stable.
    /// </remarks>
    internal static RtfDocument Parse(RtfSource source)
    {
        return Parse(source, new HashSet<RtfDiagnosticCode>());
    }

    /// <summary>
    /// Analyse une source en rendant fatals uniquement les codes strictement sélectionnés.
    /// </summary>
    /// <param name="source">Source RTF à analyser.</param>
    /// <param name="strictCodes">Codes qui doivent stopper la conversion.</param>
    /// <returns>Document récupérable lorsque aucun code sélectionné n'est rencontré.</returns>
    /// <exception cref="RtfStrictModeException">Un diagnostic sélectionné est rencontré.</exception>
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
        var diagnostics = new List<RtfDiagnostic>();

        RtfDiagnostic AddDiagnostic(
            RtfDiagnosticSeverity severity,
            RtfDiagnosticCode code,
            string message,
            string action,
            RtfDiagnosticConstruction construction,
            int? sourceOffset)
        {
            var diagnostic = new RtfDiagnostic(
                severity,
                code,
                message,
                action,
                construction,
                sourceOffset);

            diagnostics.Add(diagnostic);

            if (strictCodes.Contains(code))
            {
                throw new RtfStrictModeException(diagnostic);
            }

            return diagnostic;
        }

        var root = new RtfGroup(null!);
        var stack = new Stack<RtfGroup>();
        stack.Push(root);
        var visibleText = new StringBuilder();
        var unicodeFallbackCount = 1;
        var unicodeFallback = 0;
        int? pendingHighSurrogate = null;
        int? pendingHighSurrogateOffset = null;
        var textEncoding = CreateStrictEncoding(Encoding.GetEncoding("iso-8859-1"));
        var pendingHexBytes = new List<byte>();

        void AddIsolatedHighSurrogateDiagnostic(int? sourceOffset)
        {
            if (!pendingHighSurrogate.HasValue)
            {
                return;
            }

            AddDiagnostic(
                RtfDiagnosticSeverity.Error,
                RtfDiagnosticCode.TextDegradation,
                "Surrogate Unicode isolé dans la séquence \\u.",
                "Le surrogate est remplacé par U+FFFD.",
                RtfDiagnosticConstruction.Unicode,
                pendingHighSurrogateOffset ?? sourceOffset);
            pendingHighSurrogate = null;
            pendingHighSurrogateOffset = null;
        }

        void FlushPendingHexBytes(int? sourceOffset)
        {
            if (pendingHexBytes.Count == 0)
            {
                return;
            }

            string decoded;
            try
            {
                decoded = textEncoding.GetString(pendingHexBytes.ToArray());
            }
            catch (DecoderFallbackException)
            {
                decoded = "\uFFFD";
                AddDiagnostic(
                    RtfDiagnosticSeverity.Error,
                    RtfDiagnosticCode.TextDegradation,
                    "Séquence hexadécimale invalide ou incomplète.",
                    "La séquence est remplacée par U+FFFD.",
                    RtfDiagnosticConstruction.ControlSymbol,
                    sourceOffset);
            }
            pendingHexBytes.Clear();
            visibleText.Append(decoded);
        }

        foreach (var token in lexer.ReadAll())
        {
            if (source.Reader is RtfStreamReader streamReaderWithDiagnostics)
            {
                foreach (var diagnostic in streamReaderWithDiagnostics.DrainDiagnostics())
                {
                    AddDiagnostic(
                        diagnostic.Severity ?? RtfDiagnosticSeverity.Error,
                        diagnostic.Code ?? RtfDiagnosticCode.TextDegradation,
                        diagnostic.Message,
                        diagnostic.Action,
                        diagnostic.Construction ?? RtfDiagnosticConstruction.Stream,
                        diagnostic.SourceOffset);
                }
            }

            var group = stack.Peek();

            switch (token)
            {
                case RtfGroupStartToken:
                    FlushPendingHexBytes(token.SourceOffset);
                    AddIsolatedHighSurrogateDiagnostic(token.SourceOffset);
                    if (stack.Count > TemporaryDepthLimit)
                    {
                        throw new RtfLimitException("La limite temporaire de 256 niveaux de groupes a été dépassée.");
                    }

                    var child = new RtfGroup(group);
                    if (IsIgnored(group))
                    {
                        child.IsIgnored = true;
                    }
                    group.Groups.Add(child);
                    stack.Push(child);
                    break;

                case RtfGroupEndToken:
                    FlushPendingHexBytes(token.SourceOffset);
                    AddIsolatedHighSurrogateDiagnostic(token.SourceOffset);
                    if (stack.Count > 1)
                    {
                        stack.Pop();
                    }
                    break;

                case RtfControlWordToken controlWord:
                    FlushPendingHexBytes(controlWord.SourceOffset);
                    group.Tokens.Add(controlWord);

                    if (!string.Equals(controlWord.Name, "u", StringComparison.OrdinalIgnoreCase))
                    {
                        AddIsolatedHighSurrogateDiagnostic(controlWord.SourceOffset);
                    }

                    if (string.Equals(controlWord.Name, "fonttbl", StringComparison.OrdinalIgnoreCase))
                    {
                        group.IsIgnored = true;
                    }

                    if (string.Equals(controlWord.Name, "unknown", StringComparison.OrdinalIgnoreCase))
                    {
                        group.IsIgnored = true;
                        AddDiagnostic(
                            RtfDiagnosticSeverity.Warning,
                            RtfDiagnosticCode.UnsupportedConstruction,
                            "Constructeur RTF ignoré.",
                            "Le groupe associé est ignoré.",
                            RtfDiagnosticConstruction.ControlWord,
                            controlWord.SourceOffset);
                    }

                    if (string.Equals(controlWord.Name, "uc", StringComparison.OrdinalIgnoreCase) &&
                        controlWord.Value.HasValue &&
                        controlWord.Value.Value >= 0)
                    {
                        unicodeFallbackCount = controlWord.Value.Value;
                    }

                    if ((string.Equals(controlWord.Name, "ansicpg", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(controlWord.Name, "cpg", StringComparison.OrdinalIgnoreCase)) &&
                        controlWord.Value.HasValue)
                    {
                        var encoding = TryGetEncoding(controlWord.Value.Value);
                        if (encoding is not null &&
                            source.Reader is RtfStreamReader streamReader)
                        {
                            streamReader.Encoding = encoding;
                        }
                        if (encoding is not null)
                        {
                            textEncoding = encoding;
                        }
                        else
                        {
                            AddDiagnostic(
                                RtfDiagnosticSeverity.Warning,
                                RtfDiagnosticCode.UnknownCodePage,
                                "Page de code RTF non prise en charge : " + controlWord.Value.Value,
                                "La page de code courante est conservée.",
                                RtfDiagnosticConstruction.CodePage,
                                controlWord.SourceOffset);
                        }
                    }

                    if (string.Equals(controlWord.Name, "bin", StringComparison.OrdinalIgnoreCase) &&
                        controlWord.Value.HasValue &&
                        controlWord.Value.Value < 0)
                    {
                        AddDiagnostic(
                            RtfDiagnosticSeverity.Error,
                            RtfDiagnosticCode.TextDegradation,
                            "Longueur de payload RTF négative.",
                            "Le contrôle est ignoré.",
                            RtfDiagnosticConstruction.Binary,
                            controlWord.SourceOffset);
                    }

                    if (string.Equals(controlWord.Name, "u", StringComparison.OrdinalIgnoreCase) &&
                        controlWord.Value.HasValue &&
                        !IsIgnored(group))
                    {
                        var rawValue = controlWord.Value.Value;
                        var normalizedValue = unchecked((short)rawValue);
                        var value = rawValue is >= -32768 and <= 65535
                            ? (int)(ushort)normalizedValue
                            : rawValue;
                        if (value >= 0xd800 && value <= 0xdbff)
                        {
                            if (pendingHighSurrogate.HasValue)
                            {
                                AddIsolatedHighSurrogateDiagnostic(controlWord.SourceOffset);
                            }

                            pendingHighSurrogate = value;
                            pendingHighSurrogateOffset = controlWord.SourceOffset;
                        }
                        else if (value >= 0xdc00 && value <= 0xdfff)
                        {
                            if (pendingHighSurrogate.HasValue)
                            {
                                var scalar = 0x10000 +
                                    ((pendingHighSurrogate.Value - 0xd800) << 10) +
                                    (value - 0xdc00);
                                visibleText.Append(char.ConvertFromUtf32(scalar));
                                pendingHighSurrogate = null;
                                pendingHighSurrogateOffset = null;
                            }
                            else
                            {
                                AddDiagnostic(
                                    RtfDiagnosticSeverity.Error,
                                    RtfDiagnosticCode.TextDegradation,
                                    "Surrogate Unicode isolé dans la séquence \\u.",
                                    "Le surrogate est remplacé par U+FFFD.",
                                    RtfDiagnosticConstruction.Unicode,
                                    controlWord.SourceOffset);
                            }
                        }
                        else if (IsWithinUnicodeRange(value))
                        {
                            AddIsolatedHighSurrogateDiagnostic(controlWord.SourceOffset);
                            visibleText.Append(char.ConvertFromUtf32(value));
                        }
                        else
                        {
                            AddIsolatedHighSurrogateDiagnostic(controlWord.SourceOffset);
                            AddDiagnostic(
                                RtfDiagnosticSeverity.Error,
                                RtfDiagnosticCode.TextDegradation,
                                "Valeur Unicode RTF hors limites.",
                                "La valeur n'a pas été ajoutée au texte visible.",
                                RtfDiagnosticConstruction.Unicode,
                                controlWord.SourceOffset);
                        }

                        unicodeFallback = unicodeFallbackCount;
                    }

                    if (string.Equals(controlWord.Name, "bin", StringComparison.OrdinalIgnoreCase) &&
                        controlWord.Value.HasValue)
                    {
                        // The payload follows and is emitted as RtfBinaryToken.
                    }
                    else if (!KnownControlWords.Contains(controlWord.Name))
                    {
                        AddDiagnostic(
                            RtfDiagnosticSeverity.Warning,
                            RtfDiagnosticCode.UnsupportedConstruction,
                            "Control word RTF non pris en charge : " + controlWord.Name,
                            "Le control word est ignoré.",
                            RtfDiagnosticConstruction.ControlWord,
                            controlWord.SourceOffset);
                    }
                    break;

                case RtfControlSymbolToken controlSymbol:
                    if (controlSymbol.Symbol != '\'')
                    {
                        FlushPendingHexBytes(controlSymbol.SourceOffset);
                    }
                    group.Tokens.Add(controlSymbol);

                    if (controlSymbol.Symbol == '\'' &&
                        !controlSymbol.HexValue.HasValue)
                    {
                        AddDiagnostic(
                            RtfDiagnosticSeverity.Error,
                            RtfDiagnosticCode.TextDegradation,
                            "Séquence hexadécimale RTF invalide ou tronquée.",
                            "La séquence est ignorée.",
                            RtfDiagnosticConstruction.ControlSymbol,
                            controlSymbol.SourceOffset);
                    }

                    if (controlSymbol.Symbol == '*')
                    {
                        group.IsIgnored = true;
                    }

                    if (controlSymbol.HexValue.HasValue && !IsIgnored(group))
                    {
                        pendingHexBytes.Add((byte)controlSymbol.HexValue.Value);
                    }
                    break;

                case RtfBinaryToken binary:
                    group.Tokens.Add(binary);
                    AddDiagnostic(
                        RtfDiagnosticSeverity.Warning,
                        RtfDiagnosticCode.UnsupportedConstruction,
                        "Payload RTF binaire omis.",
                        "Le payload n'est pas ajouté au texte visible.",
                        RtfDiagnosticConstruction.Binary,
                        binary.SourceOffset);
                    break;

                case RtfTextToken text:
                    FlushPendingHexBytes(text.SourceOffset);
                    AddIsolatedHighSurrogateDiagnostic(text.SourceOffset);
                    group.Tokens.Add(text);
                    if (IsIgnored(group))
                    {
                        break;
                    }

                    var textValue = text.Text;
                    if (unicodeFallback > 0)
                    {
                        var fallbackCount = Math.Min(unicodeFallback, textValue.Length);
                        textValue = textValue.Substring(fallbackCount);
                        unicodeFallback = 0;
                    }

                    var textBuilder = new StringBuilder(textValue.Length);
                    for (var index = 0; index < textValue.Length; index++)
                    {
                        var character = textValue[index];
                        if (char.IsHighSurrogate(character))
                        {
                            if (index + 1 < textValue.Length &&
                                char.IsLowSurrogate(textValue[index + 1]))
                            {
                                textBuilder.Append(character);
                                textBuilder.Append(textValue[index + 1]);
                                index++;
                            }
                            else
                            {
                                textBuilder.Append('\uFFFD');
                                AddDiagnostic(
                                    RtfDiagnosticSeverity.Error,
                                    RtfDiagnosticCode.TextDegradation,
                                    "Surrogate Unicode isolé dans le texte.",
                                    "Le surrogate est remplacé par U+FFFD.",
                                    RtfDiagnosticConstruction.Text,
                                    text.SourceOffset);
                            }
                        }
                        else if (char.IsLowSurrogate(character))
                        {
                            textBuilder.Append('\uFFFD');
                            AddDiagnostic(
                                RtfDiagnosticSeverity.Error,
                                RtfDiagnosticCode.TextDegradation,
                                "Surrogate Unicode isolé dans le texte.",
                                "Le surrogate est remplacé par U+FFFD.",
                                RtfDiagnosticConstruction.Text,
                                text.SourceOffset);
                        }
                        else
                        {
                            textBuilder.Append(character);
                        }
                    }

                    visibleText.Append(textBuilder);
                    break;
            }
        }

        FlushPendingHexBytes(null);
        AddIsolatedHighSurrogateDiagnostic(null);

        if (source.Reader is RtfStreamReader diagnosticStreamReader)
        {
            foreach (var diagnostic in diagnosticStreamReader.DrainDiagnostics())
            {
                AddDiagnostic(
                    diagnostic.Severity ?? RtfDiagnosticSeverity.Error,
                    diagnostic.Code ?? RtfDiagnosticCode.TextDegradation,
                    diagnostic.Message,
                    diagnostic.Action,
                    diagnostic.Construction ?? RtfDiagnosticConstruction.Stream,
                    diagnostic.SourceOffset);
            }
        }

        var unbalanced = 0;
        var copy = stack;
        while (copy.Count > 1)
        {
            unbalanced++;
            copy.Pop();
        }

        if (unbalanced > 0)
        {
            AddDiagnostic(
                RtfDiagnosticSeverity.Error,
                RtfDiagnosticCode.UnbalancedGroup,
                "Le document RTF contient un groupe non fermé.",
                "Les données récupérables ont été conservées.",
                RtfDiagnosticConstruction.Group,
                null);
        }

        return new RtfDocument(
            root.Groups,
            diagnostics,
            visibleText.ToString());
    }

    /// <summary>
    /// Recherche si un groupe ou l'un de ses parents appartient à une destination ignorée.
    /// </summary>
    /// <param name="group">Groupe courant à examiner.</param>
    /// <returns><see langword="true"/> si le texte du groupe ne doit pas devenir visible.</returns>
    /// <remarks>
    /// La remontée aux parents est essentielle.
    /// Une destination ignorée peut ouvrir plusieurs sous-groupes.
    /// Chaque sous-groupe hérite de cette omission.
    /// </remarks>
    private static bool IsIgnored(RtfGroup group)
    {
        var current = group;
        while (current != null)
        {
            if (current.IsIgnored)
            {
                return true;
            }

            current = current.Parent;
        }

        return false;
    }

    /// <summary>
    /// Vérifie qu'une valeur entière peut représenter un caractère Unicode valide.
    /// </summary>
    /// <remarks>
    /// Les demi-surrogates sont exclues ici.
    /// Seuls les caractères scalaires ou les futures paires UTF-16 sont ajoutés comme texte visible.
    /// </remarks>
    private static bool IsWithinUnicodeRange(int value)
    {
        return value >= 0 &&
            value <= 0x10ffff &&
            !(value >= 0xd800 && value <= 0xdfff);
    }

    /// <summary>
    /// Résout une page de code RTF vers un encodage .NET.
    /// </summary>
    /// <remarks>
    /// Cette fonction retourne null sans modifier l'encodage courant lorsqu'une page n'est pas disponible.
    /// Le caller produit alors un diagnostic local.
    /// </remarks>
    private static Encoding? TryGetEncoding(int codePage)
    {
        if (codePage == 1252)
        {
            return CreateStrictEncoding(Encoding.GetEncoding("iso-8859-1"));
        }
        if (codePage == 65001)
        {
            return CreateStrictEncoding(Encoding.UTF8);
        }
        return null;
    }

    private static Encoding CreateStrictEncoding(Encoding encoding)
    {
        return Encoding.GetEncoding(
            encoding.CodePage,
            EncoderFallback.ExceptionFallback,
            DecoderFallback.ExceptionFallback);
    }
}
