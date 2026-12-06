namespace Coldwire.Rtf2Html.Internal;

internal sealed class RtfGroup
{
    public RtfGroup(RtfGroup parent)
    {
        Parent = parent;
    }

    internal RtfGroup Parent { get; }
    internal List<RtfGroup> Groups { get; } = new();
    internal List<RtfToken> Tokens { get; } = new();
    internal bool IsIgnored { get; set; }
}

internal sealed class RtfDocument
{
    public RtfDocument(
        IReadOnlyList<RtfGroup> rootGroups,
        IReadOnlyList<RtfDiagnostic> diagnostics,
        string visibleText)
    {
        RootGroups = rootGroups;
        Diagnostics = diagnostics;
        VisibleText = visibleText;
    }

    internal IReadOnlyList<RtfGroup> RootGroups { get; }
    internal IReadOnlyList<RtfDiagnostic> Diagnostics { get; }
    internal string VisibleText { get; }
}
