namespace Coldwire.Rtf2Html;

/// <summary>
/// Signale une erreur globale qui empêche la conversion.
/// </summary>
public class RtfConversionException : Exception
{
    internal RtfConversionException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
