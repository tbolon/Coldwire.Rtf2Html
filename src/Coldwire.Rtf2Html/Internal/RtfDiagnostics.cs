namespace Coldwire.Rtf2Html.Internal;

internal sealed class RtfDiagnostic
{
    public RtfDiagnostic(string code, string message, string action, int? sourceOffset)
    {
        Code = code;
        Message = message;
        Action = action;
        SourceOffset = sourceOffset;
    }

    internal string Code { get; }
    internal string Message { get; }
    internal string Action { get; }
    internal int? SourceOffset { get; }
}
