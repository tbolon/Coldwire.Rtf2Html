using System.Text;

namespace Coldwire.Rtf2Html.Internal;

/// <summary>
/// Contexte partagé et borné pour une conversion RTF en cours.
/// </summary>
internal sealed class RtfParserContext
{
    private readonly ISet<RtfDiagnosticCode> _strictCodes;

    private bool _finalized;

    private RtfDocument? _document;

    internal RtfParserContext(RtfSource source, ISet<RtfDiagnosticCode> strictCodes)
    {
        Source = source ?? throw new ArgumentNullException(nameof(source));
        _strictCodes = strictCodes ?? throw new ArgumentNullException(nameof(strictCodes));

        Scopes = new Stack<RtfScopeFrame>();
        Scopes.Push(new RtfScopeFrame(null, UnicodeFallbackCount));
        TextEncoding = RtfEncoding.Windows1252;
    }

    internal RtfSource Source { get; }

    internal Stack<RtfScopeFrame> Scopes { get; }

    internal Encoding TextEncoding { get; set; }

    private RtfSemanticBuilder Content { get; } = new RtfSemanticBuilder();

    /// <summary>Position du jeton en cours de traitement.</summary>
    internal int CurrentOffset { get; set; }

    internal List<RtfDiagnostic> Diagnostics { get; } = [];

    internal int UnicodeFallbackCount { get; private set; } = 1;

    internal int UnicodeFallback { get; set; }

    internal int? PendingHighSurrogate { get; set; }

    internal int? PendingHighSurrogateOffset { get; set; }

    internal List<byte> PendingHexBytes { get; } = [];

    internal Dictionary<int, RtfFont> Fonts { get; } = [];

    internal int DefaultFont { get; set; }

    /// <summary>Police en cours de déclaration dans la table des polices.</summary>
    internal int? DeclaredFont { get; set; }

    internal bool HasDanglingLeadByte =>
        PendingHexBytes.Count > 0 && RtfEncoding.EndsWithLeadByte(ResolveHexCodePage(out _), PendingHexBytes);

    internal RtfDocument Document
    {
        get
        {
            if (!_finalized)
            {
                FinalizeDocument();
            }

            return _document!;
        }
    }

    internal RtfDiagnostic AddDiagnostic(RtfDiagnosticSeverity severity, RtfDiagnosticCode code, string message, string action, RtfDiagnosticConstruction construction, int? sourceOffset = null)
    {
        var diagnostic = new RtfDiagnostic(severity, code, message, action, construction, sourceOffset);
        Diagnostics.Add(diagnostic);

        if (_strictCodes.Contains(code))
        {
            throw new RtfStrictModeException(diagnostic);
        }

        return diagnostic;
    }

    internal void FlushPendingHexBytes(int? sourceOffset)
    {
        if (PendingHexBytes.Count == 0)
        {
            return;
        }

        var codePage = ResolveHexCodePage(out var unsupportedFont);
        if (unsupportedFont && PendingHexBytes.Any(value => value >= 0x80))
        {
            AddDiagnostic(
                RtfDiagnosticSeverity.Warning, RtfDiagnosticCode.UnknownCodePage,
                "Jeu de caractères de police non décodé.", "La page de code du document est utilisée.",
                RtfDiagnosticConstruction.CodePage, sourceOffset);
        }

        var decoded = RtfEncoding.DecodeWithReplacement(codePage, [.. PendingHexBytes]);
        if (decoded.IndexOf('\uFFFD') >= 0)
        {
            AddDiagnostic(
                RtfDiagnosticSeverity.Error, RtfDiagnosticCode.TextDegradation,
                "Séquence hexadécimale invalide ou incomplète.", "La séquence est remplacée par U+FFFD.",
                RtfDiagnosticConstruction.ControlSymbol, sourceOffset);
        }

        PendingHexBytes.Clear();
        AppendText(decoded);
    }

    internal bool TrySkipUnicodeFallback()
    {
        if (UnicodeFallback <= 0 || IsCurrentScopeIgnored)
        {
            return false;
        }

        UnicodeFallback--;
        return true;
    }

    internal void AppendText(string text)
    {
        if (IsCurrentScopeIgnored)
        {
            return;
        }

        if (text.Any(IsInvalidControlCharacter))
        {
            text = new string(text.Select(character => IsInvalidControlCharacter(character) ? '\uFFFD' : character).ToArray());
            AddInvalidControlCharacterDiagnostic(CurrentOffset);
        }

        Content.Append(text, Scopes.Peek().Characteristics);
    }

    internal void AppendLineBreak()
    {
        if (!IsCurrentScopeIgnored)
        {
            Content.AppendLineBreak();
        }
    }

    internal void EndParagraph()
    {
        if (!IsCurrentScopeIgnored)
        {
            Content.EndParagraph();
        }
    }

    internal void SetCharacteristic(HtmlTextCharacteristics characteristic, bool enabled)
    {
        var scope = Scopes.Peek();
        scope.Characteristics = enabled
            ? scope.Characteristics | characteristic
            : scope.Characteristics & ~characteristic;
    }

    internal void AddHexByte(byte value)
    {
        PendingHexBytes.Add(value);
    }

    /// <summary>Page de code des apostrophes hexadécimales selon la police courante.</summary>
    private int ResolveHexCodePage(out bool unsupportedFont)
    {
        unsupportedFont = false;
        var documentCodePage = TextEncoding.CodePage;
        if (!Fonts.TryGetValue(Scopes.Peek().Font ?? DefaultFont, out var font))
        {
            return documentCodePage;
        }

        int? codePage = font.CodePage;
        if (codePage is null)
        {
            switch (font.Charset)
            {
                case null:
                case 1:
                    return documentCodePage;
                case 0:
                    return documentCodePage == 65001 ? documentCodePage : 1252;
                default:
                    codePage = RtfFont.CodePageOfCharset(font.Charset.Value);
                    break;
            }
        }

        if (codePage is int value && RtfEncoding.TryGetStrict(value) is not null)
        {
            return value;
        }

        unsupportedFont = true;
        return documentCodePage;
    }

    internal void ChangeEncoding(int codePage, int sourceOffset)
    {
        FlushPendingHexBytes(sourceOffset);

        var encoding = RtfEncoding.TryGetStrict(codePage);
        if (encoding is null)
        {
            AddDiagnostic(RtfDiagnosticSeverity.Warning, RtfDiagnosticCode.UnknownCodePage,
                $"Page de code RTF non prise en charge : {codePage}", "La page de code courante est conservée.",
                RtfDiagnosticConstruction.CodePage, sourceOffset);
            return;
        }

        if (Source.Reader is RtfStreamReader streamReader)
        {
            streamReader.Encoding = encoding;
        }

        TextEncoding = encoding;
    }

    internal void SetUnicodeFallbackCount(int count)
    {
        UnicodeFallbackCount = count;
        Scopes.Peek().UnicodeFallbackCount = count;
    }

    internal void AddIsolatedHighSurrogateDiagnostic(int? sourceOffset)
    {
        if (!PendingHighSurrogate.HasValue)
        {
            return;
        }

        AddDiagnostic(RtfDiagnosticSeverity.Error, RtfDiagnosticCode.TextDegradation,
            "Surrogate Unicode isolé dans la séquence \\u.", "Le surrogate est remplacé par U+FFFD.",
            RtfDiagnosticConstruction.Unicode, PendingHighSurrogateOffset ?? sourceOffset);

        PendingHighSurrogate = null;
        PendingHighSurrogateOffset = null;
    }

    internal void AddUnicodeValue(int rawValue, int sourceOffset)
    {
        if (IsCurrentScopeIgnored)
        {
            return;
        }

        var normalizedValue = unchecked((short)rawValue);
        var value = rawValue is >= -32768 and <= 65535 ? (int)(ushort)normalizedValue : rawValue;

        if (value >= 0xd800 && value <= 0xdbff)
        {
            FlushPendingUnicode(sourceOffset);
            PendingHighSurrogate = value;
            PendingHighSurrogateOffset = sourceOffset;
        }
        else if (value >= 0xdc00 && value <= 0xdfff)
        {
            if (PendingHighSurrogate.HasValue)
            {
                var scalar = 0x10000 + ((PendingHighSurrogate.Value - 0xd800) << 10) + (value - 0xdc00);
                AppendText(char.ConvertFromUtf32(scalar));
                PendingHighSurrogate = null;
                PendingHighSurrogateOffset = null;
            }
            else
            {
                AppendText("\uFFFD");
                AddDiagnostic(
                    RtfDiagnosticSeverity.Error, RtfDiagnosticCode.TextDegradation,
                    "Surrogate Unicode isolé dans la séquence \\u.", "Le surrogate est remplacé par U+FFFD.",
                    RtfDiagnosticConstruction.Unicode, sourceOffset);
            }
        }
        else if (IsWithinUnicodeRange(value))
        {
            FlushPendingUnicode(sourceOffset);
            AppendText(char.ConvertFromUtf32(value));
        }
        else
        {
            FlushPendingUnicode(sourceOffset);
            AddDiagnostic(
                RtfDiagnosticSeverity.Error, RtfDiagnosticCode.TextDegradation,
                "Valeur Unicode RTF hors limites.", "La valeur n'a pas été ajoutée au texte visible.",
                RtfDiagnosticConstruction.Unicode, sourceOffset);
        }

        UnicodeFallback = UnicodeFallbackCount;
    }

    internal void FlushPendingUnicode(int? sourceOffset)
    {
        if (!PendingHighSurrogate.HasValue)
        {
            return;
        }

        AppendText("\uFFFD");
        AddIsolatedHighSurrogateDiagnostic(sourceOffset);
    }

    internal void ConsumeTextFallback(string text, int sourceOffset)
    {
        var textValue = text;
        if (UnicodeFallback > 0)
        {
            var fallbackCount = UnicodeFallback;
            fallbackCount = Math.Min(fallbackCount, textValue.Length);
            textValue = textValue.Substring(startIndex: fallbackCount);
            UnicodeFallback -= fallbackCount;
        }

        if (textValue.Length == 0)
        {
            return;
        }

        FlushPendingUnicode(sourceOffset);

        var textBuilder = new StringBuilder(textValue.Length);
        var controlReported = false;
        for (var index = 0; index < textValue.Length; index++)
        {
            var character = textValue[index];
            if (char.IsHighSurrogate(character))
            {
                if (index + 1 < textValue.Length && char.IsLowSurrogate(textValue[index + 1]))
                {
                    textBuilder.Append(character);
                    textBuilder.Append(textValue[index + 1]);
                    index++;
                }
                else
                {
                    textBuilder.Append('\uFFFD');
                    AddDiagnostic(
                        RtfDiagnosticSeverity.Error, RtfDiagnosticCode.TextDegradation,
                        "Surrogate Unicode isolé dans le texte.", "Le surrogate est remplacé par U+FFFD.",
                        RtfDiagnosticConstruction.Text, sourceOffset);
                }
            }
            else if (char.IsLowSurrogate(character))
            {
                textBuilder.Append('\uFFFD');
                AddDiagnostic(
                    RtfDiagnosticSeverity.Error, RtfDiagnosticCode.TextDegradation,
                    "Surrogate Unicode isolé dans le texte.", "Le surrogate est remplacé par U+FFFD.",
                    RtfDiagnosticConstruction.Text, sourceOffset);
            }
            else if (IsInvalidControlCharacter(character))
            {
                textBuilder.Append('\uFFFD');
                if (!controlReported)
                {
                    AddInvalidControlCharacterDiagnostic(sourceOffset);
                    controlReported = true;
                }
            }
            else
            {
                textBuilder.Append(character);
            }
        }

        AppendText(textBuilder.ToString());
    }

    internal void DrainStreamDiagnostics()
    {
        if (Source.Reader is not RtfStreamReader streamReader)
        {
            return;
        }

        foreach (var diagnostic in streamReader.DrainDiagnostics())
        {
            AddDiagnostic(diagnostic.Severity, diagnostic.Code,
                diagnostic.Message, diagnostic.Action,
                diagnostic.Construction, diagnostic.SourceOffset);
        }
    }

    internal void FinalizeDocument()
    {
        if (_finalized)
        {
            return;
        }

        FlushPendingHexBytes(null);
        FlushPendingUnicode(null);

        DrainStreamDiagnostics();

        if (Scopes.Count > 1)
        {
            AddDiagnostic(
                RtfDiagnosticSeverity.Error, RtfDiagnosticCode.UnbalancedGroup,
                "Le document RTF contient un groupe non fermé.", "Les données récupérables ont été conservées.",
                RtfDiagnosticConstruction.Group, null);
        }

        _finalized = true;
        _document = new RtfDocument(Diagnostics, Content.VisibleText, Content.Build());
        Diagnostics.Clear();
        Scopes.Clear();
    }


    internal void PushScope()
    {
        var parent = Scopes.Peek();
        var frame = new RtfScopeFrame(parent, UnicodeFallbackCount)
        {
            IsIgnored = parent.IsIgnored,
            IsMetadata = parent.IsMetadata,
            Characteristics = parent.Characteristics,
            Font = parent.Font,
            IsFontTable = parent.IsFontTable,
        };
        Scopes.Push(frame);
    }

    internal void PopScope()
    {
        if (Scopes.Count > 1)
        {
            Scopes.Pop();
            UnicodeFallbackCount = Scopes.Peek().UnicodeFallbackCount;
        }
    }

    internal bool IsCurrentScopeIgnored =>
        Scopes.Count > 0 && Scopes.Peek().IsIgnored;

    private void AddInvalidControlCharacterDiagnostic(int? sourceOffset)
    {
        AddDiagnostic(
            RtfDiagnosticSeverity.Error, RtfDiagnosticCode.TextDegradation,
            "Caractère de contrôle invalide dans le texte.", "Le caractère est remplacé par U+FFFD.",
            RtfDiagnosticConstruction.Text, sourceOffset);
    }

    private static bool IsInvalidControlCharacter(char character) =>
        char.IsControl(character) && character is not ('\t' or '\r' or '\n');

    private static bool IsWithinUnicodeRange(int value)
    {
        return value >= 0 &&
            value <= 0x10ffff &&
            !(value >= 0xd800 && value <= 0xdfff);
    }
}
