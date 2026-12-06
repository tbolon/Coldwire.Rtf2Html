using System.Text;

namespace Coldwire.Rtf2Html.Internal;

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
                            "UNKNOWN-CONTROL",
                            "Constructeur RTF ignoré.",
                            "Le groupe associé est ignoré.",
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
                                "UNKNOWN-CODEPAGE",
                                "Page de code RTF non prise en charge : " + controlWord.Value.Value,
                                "La page de code courante est conservée.",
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
                            "UNKNOWN-CONTROL",
                            "Control word RTF non pris en charge : " + controlWord.Name,
                            "Le control word est ignoré.",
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
                        "BINARY-IGNORED",
                        "Payload RTF binaire omis.",
                        "Le payload n'est pas ajouté au texte visible.",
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
                "UNBALANCED-GROUP",
                "Le document RTF contient un groupe non fermé.",
                "Les données récupérables ont été conservées.",
                null));
        }

        return new RtfDocument(
            root.Groups,
            diagnostics,
            visibleText.ToString());
    }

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

    private static bool IsWithinUnicodeRange(int value)
    {
        return value >= 0 &&
            value <= 0x10ffff &&
            !(value >= 0xd800 && value <= 0xdfff);
    }

    private static Encoding? TryGetEncoding(int codePage)
    {
        if (codePage == 1252)
        {
            return Encoding.GetEncoding("iso-8859-1");
        }

        try
        {
            return Encoding.GetEncoding(codePage);
        }
        catch (ArgumentException)
        {
            return null;
        }
        catch (NotSupportedException)
        {
            return null;
        }
    }
}
