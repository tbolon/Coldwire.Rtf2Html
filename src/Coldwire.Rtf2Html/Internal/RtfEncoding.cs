using System.Text;

namespace Coldwire.Rtf2Html.Internal;

internal static class RtfEncoding
{
    internal static Encoding Windows1252 { get; } = new Windows1252Encoding();

    internal static Encoding StrictUtf8 { get; } = Encoding.GetEncoding(
        65001,
        EncoderFallback.ExceptionFallback,
        DecoderFallback.ExceptionFallback);

    internal static Encoding CreateStrict(Encoding encoding)
    {
        if (encoding.CodePage == 1252)
        {
            return Windows1252;
        }

        return Encoding.GetEncoding(
            encoding.CodePage,
            EncoderFallback.ExceptionFallback,
            DecoderFallback.ExceptionFallback);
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
            if (bytes is null)
            {
                throw new ArgumentNullException(nameof(bytes));
            }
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
            if (chars is null)
            {
                throw new ArgumentNullException(nameof(chars));
            }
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
            characters[0x93] = '\u201D';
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
            if (chars is null)
            {
                throw new ArgumentNullException(nameof(chars));
            }
            if (index < 0 || count < 0 || index > chars.Length - count)
            {
                throw new ArgumentOutOfRangeException();
            }
        }

        private static void ValidateByteRange(byte[] bytes, int index, int count)
        {
            if (bytes is null)
            {
                throw new ArgumentNullException(nameof(bytes));
            }
            if (index < 0 || count < 0 || index > bytes.Length - count)
            {
                throw new ArgumentOutOfRangeException();
            }
        }
    }
}
