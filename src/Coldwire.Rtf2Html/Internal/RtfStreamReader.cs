using System.Text;

namespace Coldwire.Rtf2Html.Internal;

/// <summary>
/// Lit une source RTF binaire sans convertir chaque résultat de lecture comme un texte isolé.
/// </summary>
/// <remarks>
/// Un <see cref="Stream"/> peut livrer moins d'octets que demandé.
/// Il peut aussi découper une séquence Unicode entre deux appels.
/// Le lecteur conserve les octets bruts jusqu'au premier '{'.
/// Il utilise ensuite un <see cref="Decoder"/> pour préserver les caractères dont les octets arrivent sur plusieurs lectures.
///
/// Les octets demandés par <c>\binN</c> sont consommés séparément.
/// Ils ne sont pas interprétés comme du texte RTF.
/// Le flux sous-jacent reste la propriété de l'appelant.
/// </remarks>
internal sealed class RtfStreamReader : TextReader
{
    private const long TemporarySizeLimit = 16L * 1024L * 1024L;
    private readonly Stream _stream;
    private readonly byte[] _readBuffer;
    private readonly Queue<byte> _rawBytes = new();
    private readonly Queue<char> _characters = new();
    private Decoder _decoder;
    private Encoding _encoding;
    private bool _started;
    private bool _endOfStream;
    private bool _decoderHasPendingBytes;
    private bool _decoderFinalized;
    private byte? _requeuedByte;
    private long _bytesRead;
    private int _sourceOffset;
    private readonly List<RtfDiagnostic> _diagnostics = new();

    /// <summary>
    /// Initialise la lecture d'un flux RTF.
    /// </summary>
    /// <param name="stream">Flux binaire à lire. Il n'est pas disposé par ce lecteur.</param>
    /// <param name="bufferSize">Taille du tampon interne. Elle doit être supérieure à zéro.</param>
    /// <exception cref="ArgumentNullException"><paramref name="stream"/> est null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="bufferSize"/> est inférieur à 1.</exception>
    /// <exception cref="RtfLimitException">Un flux seekable dépasse la limite temporaire de 16 Mo.</exception>
    public RtfStreamReader(Stream stream, int bufferSize = 4096)
    {
        if (stream is null)
        {
            throw new ArgumentNullException(nameof(stream));
        }

        if (bufferSize < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(bufferSize));
        }

        _stream = stream;
        _readBuffer = new byte[bufferSize];
        _encoding = RtfEncoding.Windows1252;
        _decoder = _encoding.GetDecoder();

        if (_stream.CanSeek)
        {
            var length = _stream.Length;
            if (length > TemporarySizeLimit)
            {
                throw new RtfLimitException("La taille maximale temporaire de 16 Mo a été dépassée.");
            }
        }
    }

    /// <summary>
    /// Change l'encodage utilisé pour les octets RTF textuels encore disponibles.
    /// </summary>
    /// <remarks>
    /// L'encodage est aussi appliqué aux apostrophes hexadécimales rencontrées ensuite.
    /// Il ne transforme pas rétroactivement les caractères déjà placés dans le buffer intermédiaire.
    /// </remarks>
    internal Encoding Encoding
    {
        get => _encoding;
        set
        {
            if (value is null)
            {
                throw new ArgumentNullException(nameof(value));
            }

            var nextEncoding = RtfEncoding.CreateStrict(value);
            if (_encoding.CodePage == nextEncoding.CodePage)
            {
                return;
            }

            ResetDecoderAtBoundary();
            _decoderHasPendingBytes = false;
            _decoderFinalized = false;
            _encoding = nextEncoding;
            _decoder = _encoding.GetDecoder();
        }
    }

    /// <summary>
    /// Position courante en octets dans le document RTF après suppression du préambule.
    /// </summary>
    internal int SourceOffset => _sourceOffset;

    /// <summary>
    /// Diagnostics produits pendant le décodage des octets du flux.
    /// </summary>
    internal IReadOnlyList<RtfDiagnostic> Diagnostics => _diagnostics;

    /// <summary>
    /// Retourne les diagnostics produits depuis la dernière lecture de ce buffer.
    /// </summary>
    internal IReadOnlyList<RtfDiagnostic> DrainDiagnostics()
    {
        if (_diagnostics.Count == 0)
        {
            return Array.Empty<RtfDiagnostic>();
        }

        var diagnostics = _diagnostics.ToArray();
        _diagnostics.Clear();
        return diagnostics;
    }

    /// <summary>
    /// Lit le prochain caractère RTF décodé.
    /// </summary>
    /// <returns>Le caractère suivant, ou -1 à la fin du flux.</returns>
    /// <remarks>
    /// Cette méthode remplit d'abord les caractères disponibles à partir du buffer brut.
    /// Le retour -1 signifie qu'aucun octet RTF exploitable ne reste.
    /// </remarks>
    public override int Peek()
    {
        FillCharacters();
        return _characters.Count == 0 ? -1 : _characters.Peek();
    }

    /// <summary>
    /// Lit le prochain caractère RTF décodé.
    /// </summary>
    /// <returns>Le caractère suivant, ou -1 à la fin du flux.</returns>
    /// <remarks>
    /// Le caractère est retiré du buffer interne.
    /// La lecture peut provoquer une lecture supplémentaire du flux sous-jacent.
    /// Cela arrive lorsqu'un caractère dépend d'octets futurs.
    /// </remarks>
    public override int Read()
    {
        FillCharacters();
        return _characters.Count == 0 ? -1 : _characters.Dequeue();
    }

    /// <summary>
    /// Consomme exactement <paramref name="count"/> octets comme payload binaire.
    /// </summary>
    /// <param name="count">Nombre d'octets binaire à retirer sans décodage texte.</param>
    /// <returns>Les octets binaires consommés.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="count"/> est négatif.</exception>
    /// <exception cref="RtfParseException">Le flux se termine avant la fin du payload.</exception>
    /// <remarks>
    /// Cette méthode empêche le lexer de confondre des octets arbitraires avec du texte RTF ou des caractères encodés.
    /// Les octets restant après les <paramref name="count"/> octets redeviennent disponibles pour la syntaxe RTF.
    /// </remarks>
    internal byte[] ReadBinaryBytes(int count)
    {
        if (count < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(count));
        }
        if (count > TemporarySizeLimit)
        {
            throw new RtfLimitException("La taille maximale temporaire de 16 Mo a été dépassée.");
        }

        ResetDecoderAtBoundary();
        _decoderHasPendingBytes = false;
        _decoderFinalized = false;
        _decoder = _encoding.GetDecoder();

        while (_rawBytes.Count < count && !_endOfStream)
        {
            ReadMoreBytes();
            PrepareStart();
        }

        if (_rawBytes.Count < count)
        {
            throw new RtfParseException("Payload RTF binaire tronqué.");
        }

        var data = new byte[count];
        for (var index = 0; index < count; index++)
        {
            data[index] = _rawBytes.Dequeue();
            _sourceOffset++;
        }

        return data;
    }

    private void FillCharacters()
    {
        while (_characters.Count == 0)
        {
            if (_rawBytes.Count == 0 && !_requeuedByte.HasValue && !_endOfStream)
            {
                ReadMoreBytes();
            }

            PrepareStart();
            if (!_started)
            {
                if (_endOfStream)
                {
                    break;
                }

                continue;
            }

            if (_rawBytes.Count == 0 && !_requeuedByte.HasValue)
            {
                if (_endOfStream)
                {
                    FlushDecoder();
                    break;
                }

                continue;
            }

            var nextByte = _requeuedByte ?? _rawBytes.Peek();
            if (_decoderHasPendingBytes &&
                nextByte is (byte)'{' or (byte)'}' or (byte)'\\')
            {
                FlushDecoderAtBoundary();
            }

            var byteValue = _requeuedByte ?? _rawBytes.Dequeue();
            _requeuedByte = null;
            var singleByte = new[] { byteValue };
            _sourceOffset++;
            var charBuffer = new char[2];
            var charsUsed = 0;
            try
            {
                _decoder.Convert(
                    singleByte,
                    0,
                    1,
                    charBuffer,
                    0,
                    charBuffer.Length,
                    false,
                    out _,
                    out charsUsed,
                    out _);
            }
            catch (ArgumentException)
            {
                if (_decoderHasPendingBytes)
                {
                    _requeuedByte = byteValue;
                    _sourceOffset--;
                }

                _decoder = _encoding.GetDecoder();
                _decoderFinalized = false;
                _decoderHasPendingBytes = false;
                charsUsed = 1;
                charBuffer[0] = '\uFFFD';
                AddFallbackDiagnostic(
                    "Séquence d'encodage invalide ou incomplète.",
                    "La séquence est remplacée par U+FFFD.");
            }

            if (charsUsed > 0)
            {
                _decoderHasPendingBytes = false;
                for (var index = 0; index < charsUsed; index++)
                {
                    var character = charBuffer[index];
                    if (_encoding.CodePage == 1252 && character == '\u201C')
                    {
                        character = '\u201D';
                    }
                    _characters.Enqueue(character);
                }
            }
            else
            {
                _decoderHasPendingBytes = true;
            }
        }
    }

    private void FlushDecoder()
    {
        if (_decoderFinalized)
        {
            return;
        }

        _decoderFinalized = true;
        _decoderHasPendingBytes = false;

        if (_encoding.CodePage == 1252)
        {
            _decoder = _encoding.GetDecoder();
            return;
        }

        var charBuffer = new char[2];
        var charsUsed = 0;
        try
        {
            _decoder.Convert(
                Array.Empty<byte>(),
                0,
                0,
                charBuffer,
                0,
                charBuffer.Length,
                true,
                out _,
                out charsUsed,
                out _);
        }
        catch (ArgumentException)
        {
            charsUsed = 1;
            charBuffer[0] = '\uFFFD';
            AddFallbackDiagnostic(
                "Séquence d'encodage incomplète en fin de flux.",
                "La séquence est remplacée par U+FFFD.");
        }

        if (charsUsed == 0)
        {
            return;
        }

        for (var index = 0; index < charsUsed; index++)
        {
            _characters.Enqueue(charBuffer[index]);
        }

        _decoder = _encoding.GetDecoder();
    }

    private void ResetDecoderAtBoundary()
    {
        _decoder = _encoding.GetDecoder();
    }

    private void FlushDecoderAtBoundary()
    {
        var charBuffer = new char[2];
        var charsUsed = 0;
        try
        {
            _decoder.Convert(
                Array.Empty<byte>(),
                0,
                0,
                charBuffer,
                0,
                charBuffer.Length,
                true,
                out _,
                out charsUsed,
                out _);
        }
        catch (ArgumentException)
        {
            _decoderHasPendingBytes = false;
            charsUsed = 1;
            charBuffer[0] = '\uFFFD';
            AddFallbackDiagnostic(
                "Séquence d'encodage incomplète à une frontière RTF.",
                "La séquence est remplacée par U+FFFD.");
        }

        for (var index = 0; index < charsUsed; index++)
        {
            _characters.Enqueue(charBuffer[index]);
        }

        _decoder = _encoding.GetDecoder();
        _decoderHasPendingBytes = false;
        _decoderFinalized = false;
    }

    private void AddFallbackDiagnostic(string message, string action)
    {
        _diagnostics.Add(new RtfDiagnostic(
            RtfDiagnosticSeverity.Error,
            RtfDiagnosticCode.TextDegradation,
            message,
            action,
            RtfDiagnosticConstruction.Stream,
            _sourceOffset));
    }


    /// <summary>
    /// Lit un nouveau bloc depuis le flux et vérifie la limite temporaire.
    /// </summary>
    /// <remarks>
    /// <see cref="Stream.Read(byte[], int, int)"/> n'est pas tenu de remplir intégralement son tampon.
    /// Cette méthode conserve tout résultat partiel.
    /// Elle recommence jusqu'à obtenir une séquence décodable ou la fin du flux.
    /// </remarks>
    private void ReadMoreBytes()
    {
        var read = _stream.Read(_readBuffer, 0, _readBuffer.Length);
        if (read == 0)
        {
            _endOfStream = true;
            return;
        }

        _bytesRead += read;
        if (_bytesRead > TemporarySizeLimit)
        {
            throw new RtfLimitException("La taille maximale temporaire de 16 Mo a été dépassée.");
        }

        for (var index = 0; index < read; index++)
        {
            _rawBytes.Enqueue(_readBuffer[index]);
        }
    }

    /// <summary>
    /// Recherche le premier '{' puis retire tout préambule précédent.
    /// </summary>
    /// <remarks>
    /// Cette étape permet au lecteur d'ignorer des octets accidentels ou un préambule de transport.
    /// Ils n'entrent pas dans le lexer.
    /// </remarks>
    private void PrepareStart()
    {
        if (_started)
        {
            return;
        }

        var bytes = _rawBytes.ToArray();
        var start = Array.IndexOf(bytes, (byte)'{');
        if (start < 0)
        {
            _rawBytes.Clear();
            return;
        }

        _rawBytes.Clear();
        for (var index = start; index < bytes.Length; index++)
        {
            _rawBytes.Enqueue(bytes[index]);
        }
        _started = true;
    }

    /// <summary>
    /// Nettoie les buffers internes lorsqu'un wrapper est disposé.
    /// </summary>
    /// <remarks>
    /// Le flux RTF fourni reste ouvert : sa propriété appartient à l'appelant.
    /// Cette méthode ne sert qu'à libérer les petites structures de lecture internes.
    /// </remarks>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _characters.Clear();
            _rawBytes.Clear();
            _diagnostics.Clear();
        }

        base.Dispose(disposing);
    }
}
