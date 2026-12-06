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
        "plain"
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
        if (source is null)
        {
            throw new ArgumentNullException(nameof(source));
        }

        var lexer = new RtfLexer(source);
        var diagnostics = new List<RtfDiagnostic>();
        var root = new RtfGroup(null!);
        var stack = new Stack<RtfGroup>();
        stack.Push(root);
        var visibleText = new StringBuilder();
        var unicodeFallbackCount = 1;
        var unicodeFallback = 0;

        foreach (var token in lexer.ReadAll())
        {
            var group = stack.Peek();

            switch (token)
            {
                case RtfGroupStartToken:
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
                    if (stack.Count > 1)
                    {
                        stack.Pop();
                    }
                    break;

                case RtfControlWordToken controlWord:
                    group.Tokens.Add(controlWord);

                    if (string.Equals(controlWord.Name, "fonttbl", StringComparison.OrdinalIgnoreCase))
                    {
                        group.IsIgnored = true;
                    }

                    if (string.Equals(controlWord.Name, "unknown", StringComparison.OrdinalIgnoreCase))
                    {
                        group.IsIgnored = true;
                        diagnostics.Add(new RtfDiagnostic(
                            RtfDiagnosticSeverity.Warning,
                            RtfDiagnosticCode.UnsupportedConstruction,
                            "Constructeur RTF ignoré.",
                            "Le groupe associé est ignoré.",
                            RtfDiagnosticConstruction.ControlWord,
                            controlWord.SourceOffset));
                    }

                    if (string.Equals(controlWord.Name, "uc", StringComparison.OrdinalIgnoreCase) &&
                        controlWord.Value.HasValue &&
                        controlWord.Value.Value >= 0)
                    {
                        unicodeFallbackCount = controlWord.Value.Value;
                    }

                    if ((string.Equals(controlWord.Name, "ansicpg", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(controlWord.Name, "cpg", StringComparison.OrdinalIgnoreCase)) &&
                        controlWord.Value.HasValue &&
                        source.Reader is RtfStreamReader streamReader)
                    {
                        var encoding = TryGetEncoding(controlWord.Value.Value);
                        if (encoding is not null)
                        {
                            streamReader.Encoding = encoding;
                        }
                        else
                        {
                            diagnostics.Add(new RtfDiagnostic(
                                RtfDiagnosticSeverity.Warning,
                                RtfDiagnosticCode.UnknownCodePage,
                                "Page de code RTF non prise en charge : " + controlWord.Value.Value,
                                "La page de code courante est conservée.",
                                RtfDiagnosticConstruction.CodePage,
                                controlWord.SourceOffset));
                        }
                    }

                    if (string.Equals(controlWord.Name, "u", StringComparison.OrdinalIgnoreCase) &&
                        controlWord.Value.HasValue &&
                        IsWithinUnicodeRange(controlWord.Value.Value) &&
                        !IsIgnored(group))
                    {
                        visibleText.Append(char.ConvertFromUtf32(controlWord.Value.Value));
                        unicodeFallback = unicodeFallbackCount;
                    }
                    else if (string.Equals(controlWord.Name, "u", StringComparison.OrdinalIgnoreCase) &&
                        controlWord.Value.HasValue &&
                        !IsWithinUnicodeRange(controlWord.Value.Value))
                    {
                        unicodeFallback = unicodeFallbackCount;
                    }

                    if (string.Equals(controlWord.Name, "bin", StringComparison.OrdinalIgnoreCase) &&
                        controlWord.Value.HasValue)
                    {
                        // The payload follows and is emitted as RtfBinaryToken.
                    }
                    else if (!KnownControlWords.Contains(controlWord.Name))
                    {
                        diagnostics.Add(new RtfDiagnostic(
                            RtfDiagnosticSeverity.Warning,
                            RtfDiagnosticCode.UnsupportedConstruction,
                            "Control word RTF non pris en charge : " + controlWord.Name,
                            "Le control word est ignoré.",
                            RtfDiagnosticConstruction.ControlWord,
                            controlWord.SourceOffset));
                    }
                    break;

                case RtfControlSymbolToken controlSymbol:
                    group.Tokens.Add(controlSymbol);

                    if (controlSymbol.Symbol == '*')
                    {
                        group.IsIgnored = true;
                    }

                    if (controlSymbol.HexValue.HasValue && !IsIgnored(group))
                    {
                        visibleText.Append((char)controlSymbol.HexValue.Value);
                    }
                    break;

                case RtfBinaryToken binary:
                    group.Tokens.Add(binary);
                    diagnostics.Add(new RtfDiagnostic(
                        RtfDiagnosticSeverity.Warning,
                        RtfDiagnosticCode.UnsupportedConstruction,
                        "Payload RTF binaire omis.",
                        "Le payload n'est pas ajouté au texte visible.",
                        RtfDiagnosticConstruction.Binary,
                        binary.SourceOffset));
                    break;

                case RtfTextToken text:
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

                    visibleText.Append(textValue);
                    break;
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
            diagnostics.Add(new RtfDiagnostic(
                RtfDiagnosticSeverity.Error,
                RtfDiagnosticCode.UnbalancedGroup,
                "Le document RTF contient un groupe non fermé.",
                "Les données récupérables ont été conservées.",
                RtfDiagnosticConstruction.Group,
                null));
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
            return Encoding.GetEncoding("iso-8859-1");
        }
        if (codePage == 65001)
        {
            return Encoding.UTF8;
        }
        return null;
    }
}
