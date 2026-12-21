namespace Coldwire.Rtf2Html.Internal;

/// <summary>
/// Cadre transitoire pour un groupe RTF actif.
/// </summary>
internal sealed class RtfScopeFrame
{
    internal RtfScopeFrame(RtfScopeFrame? parent, int unicodeFallbackCount = 1)
    {
        Parent = parent;
        UnicodeFallbackCount = unicodeFallbackCount;
    }

    internal RtfScopeFrame? Parent { get; }

    internal bool IsIgnored { get; set; } = false;

    /// <summary>Indique que la portée appartient à une table de métadonnées.</summary>
    internal bool IsMetadata { get; set; }

    internal int UnicodeFallbackCount { get; set; }

    /// <summary>Police courante ; null désigne la police par défaut du document.</summary>
    internal int? Font { get; set; }

    /// <summary>Indique que la portée appartient à la table des polices.</summary>
    internal bool IsFontTable { get; set; }

    internal HtmlTextCharacteristics Characteristics { get; set; }
}
