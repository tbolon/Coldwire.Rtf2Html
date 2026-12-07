namespace Coldwire.Rtf2Html.Internal;

/// <summary>
/// Cadre transitoire pour un groupe RTF actif.
/// </summary>
internal sealed class RtfScopeFrame
{
    internal RtfScopeFrame(RtfScopeFrame? parent)
    {
        Parent = parent;
    }

    internal RtfScopeFrame? Parent { get; }
    internal bool IsIgnored { get; set; } = false;
}
