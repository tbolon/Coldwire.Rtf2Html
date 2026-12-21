using System.Text;

namespace Coldwire.Rtf2Html.Internal;

internal static class RtfEncoding
{
    internal static Encoding Windows1252 { get; } = new Windows1252Encoding();

    internal static Encoding StrictUtf8 { get; } = Encoding.GetEncoding(
        65001,
        EncoderFallback.ExceptionFallback,
        DecoderFallback.ExceptionFallback);

    /// <summary>Pages de code décodées, en plus de 1252 et 65001.</summary>
    private static readonly HashSet<int> ExtendedCodePages =
    [
        437, 850, 874, 932, 936, 949, 950,
        1250, 1251, 1253, 1254, 1255, 1256, 1257, 1258,
        1361, 10000,
    ];

    /// <summary>Encodage strict d'une page de code, ou null si elle n'est pas disponible.</summary>
    internal static Encoding? TryGetStrict(int codePage) => codePage switch
    {
        1252 => Windows1252,
        65001 => StrictUtf8,
        _ => TryCreate(codePage, DecoderFallback.ExceptionFallback),
    };

    internal static Encoding CreateStrict(Encoding encoding) =>
        TryGetStrict(encoding.CodePage) ?? throw new NotSupportedException("Page de code non prise en charge.");

    /// <summary>
    /// Décode des octets en remplaçant chaque séquence invalide par U+FFFD, sans perdre le reste.
    /// </summary>
    internal static string DecodeWithReplacement(int codePage, byte[] bytes)
    {
        if (codePage == 1252)
        {
            var characters = new char[bytes.Length];
            for (var index = 0; index < bytes.Length; index++)
            {
                characters[index] = Windows1252Encoding.Decode(bytes[index]);
            }

            return new string(characters);
        }

        var fallback = new DecoderReplacementFallback("\uFFFD");
        var encoding = codePage == 65001
            ? Encoding.GetEncoding(65001, EncoderFallback.ExceptionFallback, fallback)
            : TryCreate(codePage, fallback)!;
        return encoding.GetString(bytes);
    }

    /// <summary>Indique que la séquence se termine par le premier octet d'un caractère sur deux octets.</summary>
    internal static bool EndsWithLeadByte(int codePage, List<byte> bytes)
    {
        if (codePage is not (932 or 936 or 949 or 950 or 1361))
        {
            return false;
        }

        var index = 0;
        while (index < bytes.Count)
        {
            var value = bytes[index];
            var isLead = codePage switch
            {
                932 => value is >= 0x81 and <= 0x9F or >= 0xE0 and <= 0xFC,
                1361 => value is >= 0x84 and <= 0xD3 or >= 0xD8 and <= 0xDE or >= 0xE0 and <= 0xF9,
                _ => value is >= 0x81 and <= 0xFE,
            };

            if (isLead && index == bytes.Count - 1)
            {
                return true;
            }

            index += isLead ? 2 : 1;
        }

        return false;
    }

    private static Encoding? TryCreate(int codePage, DecoderFallback fallback)
    {
        if (!ExtendedCodePages.Contains(codePage))
        {
            return null;
        }

        try
        {
#if NET
            // Fourni par System.Text.Encoding.CodePages, inclus dans .NET ; aucun enregistrement global.
            return CodePagesEncodingProvider.Instance.GetEncoding(codePage, EncoderFallback.ExceptionFallback, fallback);
#else
            return Encoding.GetEncoding(codePage, EncoderFallback.ExceptionFallback, fallback);
#endif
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

    private sealed class Windows1252Encoding : Encoding
    {
        private static readonly char[] Characters = CreateCharacterMap();

        internal Windows1252Encoding()
            : base(1252, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback)
        {
        }

        public override int CodePage => 1252;

        public override int GetMaxByteCount(int charCount)
        {
            if (charCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(charCount));
            }
            return charCount;
        }

        public override int GetMaxCharCount(int byteCount)
        {
            if (byteCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(byteCount));
            }
            return byteCount;
        }

        public override int GetByteCount(char[] chars, int index, int count)
        {
            ValidateCharRange(chars, index, count);
            var byteCount = 0;
            for (var position = index; position < index + count; position++)
            {
                if (FindByte(chars[position]) < 0)
                {
                    throw new EncoderFallbackException();
                }
                byteCount++;
            }
            return byteCount;
        }

        public override int GetBytes(char[] chars, int charIndex, int charCount, byte[] bytes, int byteIndex)
        {
            ValidateCharRange(chars, charIndex, charCount);
            if (bytes == null) throw new ArgumentNullException(nameof(bytes));
            if (byteIndex < 0 || byteIndex > bytes.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(byteIndex));
            }
            if (bytes.Length - byteIndex < charCount)
            {
                throw new ArgumentException("The destination buffer is too small.", nameof(bytes));
            }

            for (var position = 0; position < charCount; position++)
            {
                var value = FindByte(chars[charIndex + position]);
                if (value < 0)
                {
                    throw new EncoderFallbackException();
                }
                bytes[byteIndex + position] = (byte)value;
            }
            return charCount;
        }

        public override int GetCharCount(byte[] bytes, int index, int count)
        {
            ValidateByteRange(bytes, index, count);
            for (var position = index; position < index + count; position++)
            {
                if (Characters[bytes[position]] == '\uFFFD')
                {
                    throw new DecoderFallbackException();
                }
            }
            return count;
        }

        public override int GetChars(byte[] bytes, int byteIndex, int byteCount, char[] chars, int charIndex)
        {
            ValidateByteRange(bytes, byteIndex, byteCount);
            if (chars == null) throw new ArgumentNullException(nameof(chars));
            if (charIndex < 0 || charIndex > chars.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(charIndex));
            }
            if (chars.Length - charIndex < byteCount)
            {
                throw new ArgumentException("The destination buffer is too small.", nameof(chars));
            }

            for (var position = 0; position < byteCount; position++)
            {
                var character = Characters[bytes[byteIndex + position]];
                if (character == '\uFFFD')
                {
                    throw new DecoderFallbackException();
                }
                chars[charIndex + position] = character;
            }
            return byteCount;
        }

        internal static char Decode(byte value) => Characters[value];

        private static char[] CreateCharacterMap()
        {
            var characters = new char[256];
            for (var index = 0; index < 256; index++)
            {
                characters[index] = index < 0x80 || index >= 0xa0
                    ? (char)index
                    : '\uFFFD';
            }

            characters[0x80] = '\u20AC';
            characters[0x82] = '\u201A';
            characters[0x83] = '\u0192';
            characters[0x84] = '\u201E';
            characters[0x85] = '\u2026';
            characters[0x86] = '\u2020';
            characters[0x87] = '\u2021';
            characters[0x88] = '\u02C6';
            characters[0x89] = '\u2030';
            characters[0x8A] = '\u0160';
            characters[0x8B] = '\u2039';
            characters[0x8C] = '\u0152';
            characters[0x8E] = '\u017D';
            characters[0x91] = '\u2018';
            characters[0x92] = '\u2019';
            characters[0x93] = '\u201C';
            characters[0x94] = '\u201D';
            characters[0x95] = '\u2022';
            characters[0x96] = '\u2013';
            characters[0x97] = '\u2014';
            characters[0x98] = '\u02DC';
            characters[0x99] = '\u2122';
            characters[0x9A] = '\u0161';
            characters[0x9B] = '\u203A';
            characters[0x9C] = '\u0153';
            characters[0x9E] = '\u017E';
            characters[0x9F] = '\u0178';
            return characters;
        }

        private static int FindByte(char character)
        {
            for (var index = 0; index < Characters.Length; index++)
            {
                if (Characters[index] == character)
                {
                    return index;
                }
            }
            return -1;
        }

        private static void ValidateCharRange(char[] chars, int index, int count)
        {
            if (chars == null) throw new ArgumentNullException(nameof(chars));
            if (index < 0 || count < 0 || index > chars.Length - count)
            {
                throw new ArgumentOutOfRangeException();
            }
        }

        private static void ValidateByteRange(byte[] bytes, int index, int count)
        {
            if (bytes == null) throw new ArgumentNullException(nameof(bytes));
            if (index < 0 || count < 0 || index > bytes.Length - count)
            {
                throw new ArgumentOutOfRangeException();
            }
        }
    }
}
