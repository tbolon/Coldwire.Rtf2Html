using System.Text;

namespace Coldwire.Rtf2Html.Internal;

/// <summary>
/// Transforme une séquence RTF en jetons structurés sans interpréter sa mise en forme.
/// </summary>
/// <remarks>
/// Le lexer respecte les règles de bord du format RTF.
/// Les lettres constituent un mot de contrôle.
/// Les backslashes suivis d'un autre caractère constituent un symbole.
/// Les accolades délimitent les groupes.
/// <c>\binN</c> exige une consommation exacte d'un payload, pour un flux seulement.
/// Le lexer conserve les offsets pour permettre aux étapes suivantes d'associer un diagnostic à l'emplacement source.
/// </remarks>
internal sealed class RtfLexer
{
    private const long TemporaryCharacterLimit = 16L * 1024L * 1024L;
    private readonly TextReader _reader;
    private int _sourceOffset;
    private int _tokenCount;
    private long _charactersRead;

    /// <summary>
    /// Initialise le lexer avec une source RTF normalisée.
    /// </summary>
    /// <param name="source">Source dont les données ne sont ni copiées ni disposées.</param>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> est null.</exception>
    public RtfLexer(RtfSource source)
    {
        if (source == null) throw new ArgumentNullException(nameof(source));

        _reader = source.Reader;
    }

    /// <summary>
    /// Énumère tous les jetons RTF de la source.
    /// </summary>
    /// <remarks>
    /// La séquence reste paresseuse afin que les limites puissent être détectées pendant l'analyse.
    /// Elle ne convertit pas tout le résultat avant de traiter les données binaires.
    /// Le <see cref="RtfStreamReader"/> peut ainsi conserver les octets bruts.
    /// </remarks>
    /// <returns>Une séquence paresseuse de jetons et de leur offset temporaire.</returns>
    /// <exception cref="RtfLimitException">Le nombre temporaire de jetons dépasse 500 000.</exception>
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
                    yield return RecordToken(new RtfGroupStartToken(GetSourceOffset()));
                    break;

                case '}':
                    yield return RecordToken(new RtfGroupEndToken(GetSourceOffset()));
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

    /// <summary>
    /// Interprète le caractère suivant comme un mot de contrôle ou un symbole RTF.
    /// </summary>
    /// <remarks>
    /// Cette séparation est nécessaire parce qu'un mot de contrôle peut avoir une valeur numérique facultative.
    /// Un symbole tel que <c>\'</c> porte une donnée de deux caractères.
    /// <c>\binN</c> appelle immédiatement la lecture brute lorsque la source est un flux.
    /// La payload n'est ainsi jamais découpée en jetons textuels.
    /// </remarks>
    private IEnumerable<RtfToken> ReadControl()
    {
        var offset = GetSourceOffset();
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
            var oversized = false;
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
                if (int.TryParse(digits.ToString(), out var parsed))
                {
                    value = negative ? -parsed : parsed;
                }
                else if (string.Equals(name.ToString(), "bin", StringComparison.OrdinalIgnoreCase))
                {
                    throw new RtfLimitException("Valeur numérique RTF trop grande.");
                }
                else
                {
                    oversized = true;
                }
            }

            nextCharacter = PeekCharacter();
            if (nextCharacter == ' ')
            {
                ReadCharacter();
            }

            var control = new RtfControlWordToken(name.ToString(), value, offset, oversized);
            yield return control;

            if (string.Equals(control.Name, "bin", StringComparison.OrdinalIgnoreCase) && control.Value.HasValue && control.Value.Value >= 0)
            {
                if (control.Value.Value > TemporaryCharacterLimit)
                {
                    throw new RtfLimitException("La taille maximale temporaire de 16 Mo a été dépassée.");
                }

                if (_reader is RtfStreamReader binaryReader)
                {
                    yield return new RtfBinaryToken(binaryReader.ReadBinaryBytes(control.Value.Value), control.SourceOffset);
                }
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

                if (first >= 0 && second >= 0 && IsHex((char)first) && IsHex((char)second))
                {
                    hexValue = (HexValue((char)first) << 4) | HexValue((char)second);
                }
            }

            yield return new RtfControlSymbolToken(symbol, hexValue, offset);
        }
    }

    /// <summary>
    /// Regroupe les caractères ordinaires jusqu'au prochain caractère syntaxique.
    /// </summary>
    /// <remarks>
    /// Regrouper les caractères limite le nombre de jetons produits.
    /// Cela évite au parser de réassembler des caractères adjacents sans rôle RTF distinct.
    /// </remarks>
    private IEnumerable<RtfToken> ReadText(int firstCharacter)
    {
        var offset = GetSourceOffset();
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

    private int PeekCharacter()
    {
        return _reader.Peek();
    }

    /// <summary>
    /// Avance la position logique avec la même convention que les offsets temporaires.
    /// </summary>
    /// <remarks>
    /// Cette position sert aux diagnostics internes.
    /// Elle ne doit pas être considérée comme une unité stable de l'API publique.
    /// </remarks>
    private int ReadCharacter()
    {
        var character = _reader.Read();
        if (character >= 0)
        {
            _sourceOffset++;
            if (_reader is not RtfStreamReader)
            {
                _charactersRead++;
                if (_charactersRead > TemporaryCharacterLimit)
                {
                    throw new RtfLimitException("La taille maximale temporaire de 16 Mo a été dépassée.");
                }
            }
        }
        return character;
    }

    private int GetSourceOffset()
    {
        if (_reader is RtfStreamReader streamReader)
        {
            return Math.Max(0, streamReader.SourceOffset - 1);
        }

        return Math.Max(0, _sourceOffset - 1);
    }

    private static bool IsHex(char character)
    {
        return character is >= '0' and <= '9' or >= 'a' and <= 'f' or >= 'A' and <= 'F';
    }

    private static int HexValue(char character)
    {
        if (character is >= '0' and <= '9')
        {
            return character - '0';
        }

        return char.ToUpperInvariant(character) - 'A' + 10;
    }

    /// <summary>
    /// Limite le nombre de jetons intermédiaires.
    /// Cette garde évite une croissance explosive lorsqu'une entrée contient une répétition sans structure significative.
    /// </summary>
    /// <param name="token">Jeton produit.</param>
    /// <returns>Le même jeton après contrôle de la limite.</returns>
    /// <exception cref="RtfLimitException">Plus de 500 000 jetons sont produits.</exception>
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
