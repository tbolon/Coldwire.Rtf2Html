namespace Coldwire.Rtf2Html.Internal;

internal class RtfParseException : Exception
{
    public RtfParseException(string message)
        : base(message)
    {
    }
}

internal sealed class RtfLimitException : RtfParseException
{
    public RtfLimitException(string message)
        : base(message)
    {
    }
}
