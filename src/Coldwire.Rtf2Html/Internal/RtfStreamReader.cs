using System.Text;

namespace Coldwire.Rtf2Html.Internal;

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
    private long _bytesRead;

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
        _encoding = Encoding.UTF8;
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

    internal Encoding Encoding
    {
        get => _encoding;
        set
        {
            if (value is null)
            {
                throw new ArgumentNullException(nameof(value));
            }

            if (_encoding != value)
            {
                _encoding = value;
                _decoder = value.GetDecoder();
            }
        }
    }

    public override int Peek()
    {
        FillCharacters();
        return _characters.Count == 0 ? -1 : _characters.Peek();
    }

    public override int Read()
    {
        FillCharacters();
        return _characters.Count == 0 ? -1 : _characters.Dequeue();
    }

    internal byte[] ReadBinaryBytes(int count)
    {
        if (count < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(count));
        }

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
        }

        return data;
    }

    private void FillCharacters()
    {
        while (_characters.Count == 0)
        {
            if (_rawBytes.Count == 0 && !_endOfStream)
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

            if (_rawBytes.Count == 0)
            {
                if (_endOfStream)
                {
                    break;
                }

                continue;
            }

            var singleByte = new[] { _rawBytes.Dequeue() };
            var charBuffer = new char[2];
            _decoder.Convert(
                singleByte,
                0,
                1,
                charBuffer,
                0,
                charBuffer.Length,
                false,
                out _,
                out var charsUsed,
                out _);

            if (charsUsed > 0)
            {
                for (var index = 0; index < charsUsed; index++)
                {
                    _characters.Enqueue(charBuffer[index]);
                }
            }
        }
    }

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

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _characters.Clear();
            _rawBytes.Clear();
        }

        base.Dispose(disposing);
    }
}
