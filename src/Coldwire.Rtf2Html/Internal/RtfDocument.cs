namespace Coldwire.Rtf2Html.Internal;

/// <summary>
/// Représente un groupe RTF et son parent dans l'arborescence interne temporaire.
/// </summary>
/// <remarks>
/// La relation parent permet au parser de décider si un groupe appartient à une destination ignorée.
/// Cet état reste interne à l'implémentation.
/// </remarks>
internal sealed class RtfGroup
{
    /// <summary>
    /// Crée un groupe enfant en conservant sa relation avec le groupe englobant.
    /// </summary>
    /// <param name="parent">Groupe parent, ou null uniquement pour la racine externe du modèle.</param>
    public RtfGroup(RtfGroup parent)
    {
        Parent = parent;
    }

    /// <summary>Groupe englobant, permettant de propager les états ignorés.</summary>
    internal RtfGroup Parent { get; }
    /// <summary>Sous-groupes contenus directement dans ce groupe.</summary>
    internal List<RtfGroup> Groups { get; } = new();
    /// <summary>Jetons appartenant directement à ce groupe.</summary>
    internal List<RtfToken> Tokens { get; } = new();
    /// <summary>Indique que le contenu du groupe doit être omis du texte visible.</summary>
    internal bool IsIgnored { get; set; }
}

/// <summary>
/// Contient le texte visible récupéré, les groupes internes et les diagnostics locaux.
/// </summary>
/// <remarks>
/// Ce modèle est provisoire et reste interne.
/// Il donne au parser une représentation vérifiable sans figer l'AST ou l'API publique du produit.
/// </remarks>
internal sealed class RtfDocument
{
    /// <summary>
    /// Initialise un document interne à partir de ses racines, diagnostics et texte visible.
    /// </summary>
    /// <param name="rootGroups">Groupes trouvés à la racine.</param>
    /// <param name="diagnostics">Anomalies locales observables.</param>
    /// <param name="visibleText">Texte visible récupéré dans l'ordre des jetons.</param>
    public RtfDocument(
        IReadOnlyList<RtfGroup> rootGroups,
        IReadOnlyList<RtfDiagnostic> diagnostics,
        string visibleText)
    {
        RootGroups = rootGroups;
        Diagnostics = diagnostics;
        VisibleText = visibleText;
    }

    /// <summary>Groupes situés à la racine de l'arborescence interne.</summary>
    internal IReadOnlyList<RtfGroup> RootGroups { get; }
    /// <summary>Anomalies récupérables collectées pendant l'analyse.</summary>
    internal IReadOnlyList<RtfDiagnostic> Diagnostics { get; }
    /// <summary>Texte visible obtenu après application des règles de récupération.</summary>
    internal string VisibleText { get; }
}
