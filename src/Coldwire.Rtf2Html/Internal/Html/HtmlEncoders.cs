using System.Text;

namespace Coldwire.Rtf2Html.Internal;

/// <summary>
/// Encode séparément les valeurs destinées au texte HTML et aux valeurs d'attribut.
/// </summary>
internal static class HtmlEncoders
{
    internal static string EncodeText(string value, out int invalidCharacterCount)
    {
        if (value is null)
        {
            throw new ArgumentNullException(nameof(value));
        }

        var builder = new StringBuilder(value.Length);
        invalidCharacterCount = 0;

        for (var index = 0; index < value.Length; index++)
        {
            var character = value[index];

            if (char.IsHighSurrogate(character))
            {
                if (index + 1 < value.Length && char.IsLowSurrogate(value[index + 1]))
                {
                    builder.Append(character);
                    builder.Append(value[index + 1]);
                    index++;
                }
                else
                {
                    builder.Append('\uFFFD');
                    invalidCharacterCount++;
                }

                continue;
            }

            if (char.IsLowSurrogate(character))
            {
                builder.Append('\uFFFD');
                invalidCharacterCount++;
                continue;
            }

            if (IsInvalidTextCharacter(character))
            {
                builder.Append('\uFFFD');
                invalidCharacterCount++;
                continue;
            }

            switch (character)
            {
                case '&':
                    builder.Append("&amp;");
                    break;
                case '<':
                    builder.Append("&lt;");
                    break;
                case '>':
                    builder.Append("&gt;");
                    break;
                default:
                    builder.Append(character);
                    break;
            }
        }

        return builder.ToString();
    }

    internal static string EncodeAttribute(string value, out int invalidCharacterCount)
    {
        if (value is null)
        {
            throw new ArgumentNullException(nameof(value));
        }

        var builder = new StringBuilder(value.Length);
        invalidCharacterCount = 0;

        for (var index = 0; index < value.Length; index++)
        {
            var character = value[index];

            if (char.IsHighSurrogate(character))
            {
                if (index + 1 < value.Length && char.IsLowSurrogate(value[index + 1]))
                {
                    builder.Append(character);
                    builder.Append(value[index + 1]);
                    index++;
                }
                else
                {
                    builder.Append('\uFFFD');
                    invalidCharacterCount++;
                }

                continue;
            }

            if (char.IsLowSurrogate(character))
            {
                builder.Append('\uFFFD');
                invalidCharacterCount++;
                continue;
            }

            if (IsInvalidAttributeCharacter(character))
            {
                invalidCharacterCount++;
                continue;
            }

            switch (character)
            {
                case '&':
                    builder.Append("&amp;");
                    break;
                case '"':
                    builder.Append("&quot;");
                    break;
                case '\'':
                    builder.Append("&#39;");
                    break;
                case '<':
                    builder.Append("&lt;");
                    break;
                case '>':
                    builder.Append("&gt;");
                    break;
                default:
                    builder.Append(character);
                    break;
            }
        }

        return builder.ToString();
    }

    internal static bool IsInvalidTextCharacter(char character)
    {
        if (character == '\u0000')
        {
            return true;
        }

        if (character == '\u0009' || character == '\u000A' || character == '\u000D')
        {
            return false;
        }

        return char.IsControl(character) || char.IsSurrogate(character);
    }

    private static bool IsInvalidAttributeCharacter(char character)
    {
        return char.IsControl(character) ||
            char.IsSurrogate(character) ||
            character == '\u0000';
    }
}
