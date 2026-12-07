using System;
using System.Collections.Generic;
using System.Text;

namespace Coldwire.Rtf2Html.Internal;

/// <summary>
/// Contexte partagé et borné pour une conversion RTF en cours.
/// </summary>
internal sealed class RtfParserContext
{
    private readonly ISet<RtfDiagnosticCode> _strictCodes;

    internal RtfParserContext(RtfSource source, ISet<RtfDiagnosticCode> strictCodes)
    {
        Source = source ?? throw new ArgumentNullException(nameof(source));
        _strictCodes = strictCodes ?? throw new ArgumentNullException(nameof(strictCodes));

        Scopes = new Stack<RtfScopeFrame>();
        Scopes.Push(new RtfScopeFrame(null, _unicodeFallbackCount));
        TextEncoding = RtfEncoding.Windows1252;
    }

    internal RtfSource Source { get; }
    internal Stack<RtfScopeFrame> Scopes { get; }
    internal Encoding TextEncoding { get; set; }
    internal StringBuilder VisibleText { get; } = new StringBuilder();
    internal List<RtfDiagnostic> Diagnostics { get; } = new List<RtfDiagnostic>();

    private int _unicodeFallbackCount = 1;
    internal int UnicodeFallbackCount => _unicodeFallbackCount;
    internal int UnicodeFallback { get; set; }
    internal int? PendingHighSurrogate { get; set; }
    internal int? PendingHighSurrogateOffset { get; set; }
    internal List<byte> PendingHexBytes { get; } = new List<byte>();

    private bool _finalized;
    private RtfDocument? _document;

    internal RtfDocument Document
    {
        get
        {
            if (!_finalized)
            {
                FinalizeDocument();
            }

            return _document ??= new RtfDocument(Diagnostics, VisibleText.ToString());
        }
    }

    internal RtfDiagnostic AddDiagnostic(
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

        string decoded;
        try
        {
            decoded = TextEncoding.GetString(PendingHexBytes.ToArray());
            if (TextEncoding.CodePage == 1252)
            {
                decoded = decoded.Replace('\u201C', '\u201D');
            }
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

        PendingHexBytes.Clear();
        VisibleText.Append(decoded);
    }

    internal void AddHexByte(byte value)
    {
        PendingHexBytes.Add(value);
    }

    internal Encoding? TryGetEncoding(int codePage)
    {
        if (codePage == 1252)
        {
            return RtfEncoding.Windows1252;
        }
        if (codePage == 65001)
        {
            return RtfEncoding.StrictUtf8;
        }
        return null;
    }

    internal void ChangeEncoding(int codePage, int sourceOffset)
    {
        FlushPendingHexBytes(sourceOffset);

        var encoding = TryGetEncoding(codePage);
        if (encoding is null)
        {
            AddDiagnostic(
                RtfDiagnosticSeverity.Warning,
                RtfDiagnosticCode.UnknownCodePage,
                "Page de code RTF non prise en charge : " + codePage,
                "La page de code courante est conservée.",
                RtfDiagnosticConstruction.CodePage,
                sourceOffset);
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
        _unicodeFallbackCount = count;
        Scopes.Peek().UnicodeFallbackCount = count;
    }

    internal void AddIsolatedHighSurrogateDiagnostic(int? sourceOffset)
    {
        if (!PendingHighSurrogate.HasValue)
        {
            return;
        }

        AddDiagnostic(
            RtfDiagnosticSeverity.Error,
            RtfDiagnosticCode.TextDegradation,
            "Surrogate Unicode isolé dans la séquence \\u.",
            "Le surrogate est remplacé par U+FFFD.",
            RtfDiagnosticConstruction.Unicode,
            PendingHighSurrogateOffset ?? sourceOffset);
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
        var value = rawValue is >= -32768 and <= 65535
            ? (int)(ushort)normalizedValue
            : rawValue;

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
                var scalar = 0x10000 +
                    ((PendingHighSurrogate.Value - 0xd800) << 10) +
                    (value - 0xdc00);
                VisibleText.Append(char.ConvertFromUtf32(scalar));
                PendingHighSurrogate = null;
                PendingHighSurrogateOffset = null;
            }
            else
            {
                VisibleText.Append('\uFFFD');
                AddDiagnostic(
                    RtfDiagnosticSeverity.Error,
                    RtfDiagnosticCode.TextDegradation,
                    "Surrogate Unicode isolé dans la séquence \\u.",
                    "Le surrogate est remplacé par U+FFFD.",
                    RtfDiagnosticConstruction.Unicode,
                    sourceOffset);
            }
        }
        else if (IsWithinUnicodeRange(value))
        {
            FlushPendingUnicode(sourceOffset);
            VisibleText.Append(char.ConvertFromUtf32(value));
        }
        else
        {
            FlushPendingUnicode(sourceOffset);
            AddDiagnostic(
                RtfDiagnosticSeverity.Error,
                RtfDiagnosticCode.TextDegradation,
                "Valeur Unicode RTF hors limites.",
                "La valeur n'a pas été ajoutée au texte visible.",
                RtfDiagnosticConstruction.Unicode,
                sourceOffset);
        }

        UnicodeFallback = UnicodeFallbackCount;
    }

    internal void FlushPendingUnicode(int? sourceOffset)
    {
        if (!PendingHighSurrogate.HasValue)
        {
            return;
        }

        VisibleText.Append('\uFFFD');
        AddIsolatedHighSurrogateDiagnostic(sourceOffset);
    }

    internal void ConsumeTextFallback(string text, int sourceOffset)
    {
        FlushPendingUnicode(sourceOffset);

        var textValue = text;
        if (UnicodeFallback > 0)
        {
            var fallbackCount = UnicodeFallback;
            fallbackCount = Math.Min(fallbackCount, textValue.Length);
            textValue = textValue.Substring(fallbackCount);
            UnicodeFallback = 0;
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
                        sourceOffset);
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
                    sourceOffset);
            }
            else
            {
                textBuilder.Append(character);
            }
        }

        VisibleText.Append(textBuilder);
    }

    internal void DrainStreamDiagnostics()
    {
        if (Source.Reader is not RtfStreamReader streamReader)
        {
            return;
        }

        foreach (var diagnostic in streamReader.DrainDiagnostics())
        {
            AddDiagnostic(
                diagnostic.Severity,
                diagnostic.Code,
                diagnostic.Message,
                diagnostic.Action,
                diagnostic.Construction,
                diagnostic.SourceOffset);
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
                RtfDiagnosticSeverity.Error,
                RtfDiagnosticCode.UnbalancedGroup,
                "Le document RTF contient un groupe non fermé.",
                "Les données récupérables ont été conservées.",
                RtfDiagnosticConstruction.Group,
                null);
        }

        _finalized = true;
        _document = new RtfDocument(Diagnostics, VisibleText.ToString());
        VisibleText.Clear();
        Diagnostics.Clear();
        Scopes.Clear();
    }


    internal void PushScope()
    {
        var parent = Scopes.Peek();
        var frame = new RtfScopeFrame(parent, _unicodeFallbackCount)
        {
            IsIgnored = parent.IsIgnored,
        };
        Scopes.Push(frame);
    }

    internal void PopScope()
    {
        if (Scopes.Count > 1)
        {
            Scopes.Pop();
            _unicodeFallbackCount = Scopes.Peek().UnicodeFallbackCount;
        }
    }

    internal bool IsCurrentScopeIgnored =>
        Scopes.Count > 0 && Scopes.Peek().IsIgnored;

    private static bool IsWithinUnicodeRange(int value)
    {
        return value >= 0 &&
            value <= 0x10ffff &&
            !(value >= 0xd800 && value <= 0xdfff);
    }
}
