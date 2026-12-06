using System.Text;

namespace Coldwire.Rtf2Html.Internal;

internal sealed class RtfSource
{
    public RtfSource(string rtf)
    {
        if (rtf is null)
        {
            throw new ArgumentNullException(nameof(rtf));
        }
        Reader = new StringReader(rtf);
    }

    public RtfSource(TextReader reader)
    {
        if (reader is null)
        {
            throw new ArgumentNullException(nameof(reader));
        }
        Reader = reader;
    }

    public RtfSource(Stream stream)
    {
        if (stream is null)
        {
            throw new ArgumentNullException(nameof(stream));
        }
        Reader = new RtfStreamReader(stream);
    }

    internal TextReader Reader { get; }
}
