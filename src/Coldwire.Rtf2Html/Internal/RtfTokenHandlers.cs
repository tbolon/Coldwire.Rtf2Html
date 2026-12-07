using System;
using System.Collections.Generic;
using System.Text;

namespace Coldwire.Rtf2Html.Internal;

internal sealed class RtfGroupStartHandler : IRtfTokenHandler
{
    public void Handle(RtfParserContext context, RtfToken token)
    {
        context.DrainStreamDiagnostics();
        var groupStart = (RtfGroupStartToken)token;
        context.FlushPendingHexBytes(groupStart.SourceOffset);
        context.AddIsolatedHighSurrogateDiagnostic(groupStart.SourceOffset);

        if (context.Groups.Count > 256)
        {
            throw new RtfLimitException("La limite temporaire de 256 niveaux de groupes a été dépassée.");
        }

        var parent = context.Groups.Peek();
        var child = new RtfGroup(parent);
        if (RtfTokenHandlerHelpers.IsIgnored(context, parent))
        {
            child.IsIgnored = true;
        }
        parent.Groups.Add(child);
        context.Groups.Push(child);
        context.PushScope();
        context.Scopes.Peek().IsIgnored = RtfTokenHandlerHelpers.IsIgnored(context, child);
    }
}

internal sealed class RtfGroupEndHandler : IRtfTokenHandler
{
    public void Handle(RtfParserContext context, RtfToken token)
    {
        context.DrainStreamDiagnostics();
        var groupEnd = (RtfGroupEndToken)token;
        context.FlushPendingHexBytes(groupEnd.SourceOffset);
        context.AddIsolatedHighSurrogateDiagnostic(groupEnd.SourceOffset);

        if (context.Groups.Count > 1)
        {
            context.Groups.Pop();
        }
        context.PopScope();
    }
}

internal sealed class RtfControlWordHandler : IRtfTokenHandler
{
    private static readonly HashSet<string> KnownControlWords =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase)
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

    public void Handle(RtfParserContext context, RtfToken token)
    {
        context.DrainStreamDiagnostics();
        var controlWord = (RtfControlWordToken)token;
        context.FlushPendingHexBytes(controlWord.SourceOffset);

        var group = context.Groups.Peek();
        group.Tokens.Add(controlWord);

        if (!string.Equals(controlWord.Name, "u", StringComparison.OrdinalIgnoreCase))
        {
            context.AddIsolatedHighSurrogateDiagnostic(controlWord.SourceOffset);
        }

        if (string.Equals(controlWord.Name, "fonttbl", StringComparison.OrdinalIgnoreCase))
        {
            context.Scopes.Peek().IsIgnored = true;
            group.IsIgnored = true;
        }

        if (string.Equals(controlWord.Name, "unknown", StringComparison.OrdinalIgnoreCase))
        {
            context.Scopes.Peek().IsIgnored = true;
            group.IsIgnored = true;
            context.AddDiagnostic(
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
            context.UnicodeFallbackCount = controlWord.Value.Value;
        }

        if ((string.Equals(controlWord.Name, "ansicpg", StringComparison.OrdinalIgnoreCase) ||
             string.Equals(controlWord.Name, "cpg", StringComparison.OrdinalIgnoreCase)) &&
            controlWord.Value.HasValue)
        {
            context.FlushPendingHexBytes(controlWord.SourceOffset);
            var encoding = RtfTokenHandlerHelpers.TryGetEncoding(controlWord.Value.Value);
            if (encoding is not null &&
                context.Source.Reader is RtfStreamReader streamReader)
            {
                streamReader.Encoding = encoding;
            }
            if (encoding is not null)
            {
                context.TextEncoding = encoding;
            }
            else
            {
                context.AddDiagnostic(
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
            context.AddDiagnostic(
                RtfDiagnosticSeverity.Error,
                RtfDiagnosticCode.TextDegradation,
                "Longueur de payload RTF négative.",
                "Le contrôle est ignoré.",
                RtfDiagnosticConstruction.Binary,
                controlWord.SourceOffset);
        }

        RtfTokenHandlerHelpers.HandleUnicodeControl(context, controlWord);

        if (!string.Equals(controlWord.Name, "bin", StringComparison.OrdinalIgnoreCase) ||
            !controlWord.Value.HasValue)
        {
            if (!KnownControlWords.Contains(controlWord.Name))
            {
                context.AddDiagnostic(
                    RtfDiagnosticSeverity.Warning,
                    RtfDiagnosticCode.UnsupportedConstruction,
                    "Control word RTF non pris en charge : " + controlWord.Name,
                    "Le control word est ignoré.",
                    RtfDiagnosticConstruction.ControlWord,
                    controlWord.SourceOffset);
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
        if (controlSymbol.Symbol != '\'')
        {
            context.FlushPendingHexBytes(controlSymbol.SourceOffset);
        }

        var group = context.Groups.Peek();
        group.Tokens.Add(controlSymbol);

        if (controlSymbol.Symbol == '\'' &&
            !controlSymbol.HexValue.HasValue)
        {
            context.AddDiagnostic(
                RtfDiagnosticSeverity.Error,
                RtfDiagnosticCode.TextDegradation,
                "Séquence hexadécimale RTF invalide ou tronquée.",
                "La séquence est ignorée.",
                RtfDiagnosticConstruction.ControlSymbol,
                controlSymbol.SourceOffset);
        }

        if (controlSymbol.Symbol == '*')
        {
            context.Scopes.Peek().IsIgnored = true;
            group.IsIgnored = true;
        }

        if (controlSymbol.HexValue.HasValue &&
            !RtfTokenHandlerHelpers.IsIgnored(context, group))
        {
            context.PendingHexBytes.Add((byte)controlSymbol.HexValue.Value);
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
        context.AddIsolatedHighSurrogateDiagnostic(text.SourceOffset);

        var group = context.Groups.Peek();
        group.Tokens.Add(text);
        if (RtfTokenHandlerHelpers.IsIgnored(context, group))
        {
            return;
        }

        var textValue = text.Text;
        if (context.UnicodeFallback > 0)
        {
            var fallbackCount = Math.Min(context.UnicodeFallback, textValue.Length);
            textValue = textValue.Substring(fallbackCount);
            context.UnicodeFallback = 0;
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
                    RtfTokenHandlerHelpers.AddSurrogateTextDiagnostic(context, text.SourceOffset);
                }
            }
            else if (char.IsLowSurrogate(character))
            {
                textBuilder.Append('\uFFFD');
                RtfTokenHandlerHelpers.AddSurrogateTextDiagnostic(context, text.SourceOffset);
            }
            else
            {
                textBuilder.Append(character);
            }
        }

        context.VisibleText.Append(textBuilder);
    }
}

internal sealed class RtfBinaryHandler : IRtfTokenHandler
{
    public void Handle(RtfParserContext context, RtfToken token)
    {
        context.DrainStreamDiagnostics();
        var binary = (RtfBinaryToken)token;
        context.Groups.Peek().Tokens.Add(binary);
        context.AddDiagnostic(
            RtfDiagnosticSeverity.Warning,
            RtfDiagnosticCode.UnsupportedConstruction,
            "Payload RTF binaire omis.",
            "Le payload n'est pas ajouté au texte visible.",
            RtfDiagnosticConstruction.Binary,
            binary.SourceOffset);
    }
}

internal static class RtfTokenHandlerHelpers
{
    internal static bool IsIgnored(RtfParserContext context, RtfGroup group)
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

        return context.IsCurrentScopeIgnored;
    }

    internal static Encoding? TryGetEncoding(int codePage)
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

    internal static void HandleUnicodeControl(RtfParserContext context, RtfControlWordToken controlWord)
    {
        if (!string.Equals(controlWord.Name, "u", StringComparison.OrdinalIgnoreCase) ||
            !controlWord.Value.HasValue ||
            IsIgnored(context, context.Groups.Peek()))
        {
            return;
        }

        var rawValue = controlWord.Value.Value;
        var normalizedValue = unchecked((short)rawValue);
        var value = rawValue is >= -32768 and <= 65535
            ? (int)(ushort)normalizedValue
            : rawValue;

        if (value >= 0xd800 && value <= 0xdbff)
        {
            if (context.PendingHighSurrogate.HasValue)
            {
                context.AddIsolatedHighSurrogateDiagnostic(controlWord.SourceOffset);
            }
            context.PendingHighSurrogate = value;
            context.PendingHighSurrogateOffset = controlWord.SourceOffset;
        }
        else if (value >= 0xdc00 && value <= 0xdfff)
        {
            if (context.PendingHighSurrogate.HasValue)
            {
                var scalar = 0x10000 +
                    ((context.PendingHighSurrogate.Value - 0xd800) << 10) +
                    (value - 0xdc00);
                context.VisibleText.Append(char.ConvertFromUtf32(scalar));
                context.PendingHighSurrogate = null;
                context.PendingHighSurrogateOffset = null;
            }
            else
            {
                context.AddDiagnostic(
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
            context.AddIsolatedHighSurrogateDiagnostic(controlWord.SourceOffset);
            context.VisibleText.Append(char.ConvertFromUtf32(value));
        }
        else
        {
            context.AddIsolatedHighSurrogateDiagnostic(controlWord.SourceOffset);
            context.AddDiagnostic(
                RtfDiagnosticSeverity.Error,
                RtfDiagnosticCode.TextDegradation,
                "Valeur Unicode RTF hors limites.",
                "La valeur n'a pas été ajoutée au texte visible.",
                RtfDiagnosticConstruction.Unicode,
                controlWord.SourceOffset);
        }

        context.UnicodeFallback = context.UnicodeFallbackCount;
    }

    internal static void AddSurrogateTextDiagnostic(RtfParserContext context, int sourceOffset)
    {
        context.AddDiagnostic(
            RtfDiagnosticSeverity.Error,
            RtfDiagnosticCode.TextDegradation,
            "Surrogate Unicode isolé dans le texte.",
            "Le surrogate est remplacé par U+FFFD.",
            RtfDiagnosticConstruction.Text,
            sourceOffset);
    }

    private static bool IsWithinUnicodeRange(int value)
    {
        return value >= 0 &&
            value <= 0x10ffff &&
            !(value >= 0xd800 && value <= 0xdfff);
    }

    private static Encoding CreateStrictEncoding(Encoding encoding)
    {
        return Encoding.GetEncoding(
            encoding.CodePage,
            EncoderFallback.ExceptionFallback,
            DecoderFallback.ExceptionFallback);
    }
}
