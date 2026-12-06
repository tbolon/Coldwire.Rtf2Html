using System.Text;

namespace Coldwire.Rtf2Html.Internal;

internal sealed class RtfLexer
{
    private readonly TextReader _reader;
    private int _sourceOffset;
    private int _tokenCount;

    public RtfLexer(RtfSource source)
    {
        if (source is null)
        {
            throw new ArgumentNullException(nameof(source));
        }

        _reader = source.Reader;
    }

    internal IEnumerable<RtfToken> ReadAll()
    {
        while (true)
        {
            var character = ReadCharacter();
            if (character < 0)
            {
                yield break;
            }

            switch (character)
            {
                case '{':
                    yield return RecordToken(new RtfGroupStartToken(_sourceOffset - 1));
                    break;
                case '}':
                    yield return RecordToken(new RtfGroupEndToken(_sourceOffset - 1));
                    break;
                case '\\':
                    foreach (var token in ReadControl())
                    {
                        yield return RecordToken(token);
                    }
                    break;
                default:
                    foreach (var token in ReadText(character))
                    {
                        yield return RecordToken(token);
                    }
                    break;
            }
        }
    }

    private IEnumerable<RtfToken> ReadControl()
    {
        var offset = _sourceOffset - 1;
        var character = ReadCharacter();
        if (character < 0)
        {
            yield break;
        }

        if (char.IsLetter((char)character))
        {
            var name = new StringBuilder();
            name.Append((char)character);

            while (true)
            {
                var next = PeekCharacter();
                if (next < 0 || !char.IsLetter((char)next))
                {
                    break;
                }

                name.Append((char)ReadCharacter());
            }

            var value = default(int?);
            var negative = false;
            var nextCharacter = PeekCharacter();
            if (nextCharacter == '-')
            {
                negative = true;
                ReadCharacter();
            }

            var digits = new StringBuilder();
            while (true)
            {
                nextCharacter = PeekCharacter();
                if (nextCharacter < 0 || !char.IsDigit((char)nextCharacter))
                {
                    break;
                }

                digits.Append((char)ReadCharacter());
            }

            if (digits.Length > 0)
            {
                var parsed = int.Parse(digits.ToString(), System.Globalization.CultureInfo.InvariantCulture);
                value = negative ? -parsed : parsed;
            }

            nextCharacter = PeekCharacter();
            if (nextCharacter == ' ')
            {
                ReadCharacter();
            }

            var control = new RtfControlWordToken(name.ToString(), value, offset);
            yield return control;

            if (string.Equals(control.Name, "bin", StringComparison.OrdinalIgnoreCase) &&
                control.Value.HasValue &&
                control.Value.Value >= 0)
            {
                var data = ReadBinary(control.Value.Value);
                yield return new RtfBinaryToken(data, _sourceOffset);
            }
        }
        else
        {
            var symbol = (char)character;
            int? hexValue = null;

            if (symbol == '\'')
            {
                var first = ReadCharacter();
                var second = ReadCharacter();
                if (first >= 0 && second >= 0 &&
                    IsHex((char)first) &&
                    IsHex((char)second))
                {
                    hexValue = (HexValue((char)first) << 4) | HexValue((char)second);
                }
            }

            yield return new RtfControlSymbolToken(symbol, hexValue, offset);
        }
    }

    private IEnumerable<RtfToken> ReadText(int firstCharacter)
    {
        var offset = _sourceOffset - 1;
        var text = new StringBuilder();
        text.Append((char)firstCharacter);

        while (true)
        {
            var character = PeekCharacter();
            if (character < 0 || character == '{' || character == '}' || character == '\\')
            {
                break;
            }

            text.Append((char)ReadCharacter());
        }

        yield return new RtfTextToken(text.ToString(), offset);
    }

    private byte[] ReadBinary(int count)
    {
        if (_reader is RtfStreamReader streamReader)
        {
            return streamReader.ReadBinaryBytes(count);
        }

        var chars = new char[count];
        var read = 0;

        while (read < count)
        {
            var character = ReadCharacter();
            if (character < 0)
            {
                break;
            }

            chars[read++] = (char)character;
        }

        var payload = new char[read];
        Array.Copy(chars, payload, read);
        return Encoding.UTF8.GetBytes(payload);
    }

    private int PeekCharacter()
    {
        return _reader.Peek();
    }

    private int ReadCharacter()
    {
        var character = _reader.Read();
        if (character >= 0)
        {
            _sourceOffset++;
        }
        return character;
    }

    private static bool IsHex(char character)
    {
        return character is >= '0' and <= '9'
            or >= 'a' and <= 'f'
            or >= 'A' and <= 'F';
    }

    private static int HexValue(char character)
    {
        if (character is >= '0' and <= '9')
        {
            return character - '0';
        }

        return char.ToUpperInvariant(character) - 'A' + 10;
    }

    private RtfToken RecordToken(RtfToken token)
    {
        _tokenCount++;
        if (_tokenCount > 500000)
        {
            throw new RtfLimitException("La limite temporaire de 500 000 tokens a été dépassée.");
        }

        return token;
    }
}
