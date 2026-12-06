namespace Coldwire.Rtf2Html.Internal;

/// <summary>
/// Sévérité interne utilisée pour distinguer une perte récupérable d'une dégradation plus grave.
/// </summary>
internal enum RtfDiagnosticSeverity
{
    Warning,
    Error,
}

/// <summary>
/// Code large permettant de sélectionner les anomalies en mode strict.
/// </summary>
internal enum RtfDiagnosticCode
{
    UnsupportedConstruction,
    TextDegradation,
    UnbalancedGroup,
    UnknownCodePage,
}

/// <summary>
/// Zone générale du modèle RTF à laquelle un diagnostic est attaché.
/// </summary>
internal enum RtfDiagnosticConstruction
{
    ControlWord,
    ControlSymbol,
    Group,
    Binary,
    Unicode,
    CodePage,
    Stream,
    Text,
}

/// <summary>
/// Décrit une perte locale, un remplacement ou une construction ignorée.
/// </summary>
/// <remarks>
/// Un diagnostic ne signifie pas que toute la conversion échoue.
/// Il fournit l'action déjà appliquée afin que le consommateur interne puisse expliquer une dégradation.
/// Il évite ainsi d'inférer le comportement du lexer ou du parser.
/// </remarks>
internal sealed class RtfDiagnostic
{
    /// <summary>
    /// Initialise un diagnostic temporaire lié à une construction RTF.
    /// </summary>
    /// <param name="code">Code stable utilisé pour comparer et tester les anomalies.</param>
    /// <param name="message">Description lisible de l'anomalie.</param>
    /// <param name="action">Action déjà appliquée au texte ou au modèle.</param>
    /// <param name="sourceOffset">Position source temporaire, lorsqu'elle est disponible.</param>
    public RtfDiagnostic(string code, string message, string action, int? sourceOffset)
    {
        CodeText = code;
        Message = message;
        Action = action;
        SourceOffset = sourceOffset;
    }

    /// <summary>
    /// Initialise un diagnostic structuré avec sa sévérité, son code large et sa construction.
    /// </summary>
    public RtfDiagnostic(
        RtfDiagnosticSeverity severity,
        RtfDiagnosticCode code,
        string message,
        string action,
        RtfDiagnosticConstruction construction,
        int? sourceOffset)
    {
        Severity = severity;
        Code = code;
        Message = message;
        Action = action;
        Construction = construction;
        SourceOffset = sourceOffset;
    }

    /// <summary>Sévérité du diagnostic structuré.</summary>
    internal RtfDiagnosticSeverity? Severity { get; }
    /// <summary>Code large du diagnostic structuré.</summary>
    internal RtfDiagnosticCode? Code { get; }
    /// <summary>Code historique temporaire conservé pendant la migration.</summary>
    internal string? CodeText { get; }
    /// <summary>Zone générale du modèle RTF concernée.</summary>
    internal RtfDiagnosticConstruction? Construction { get; }
    /// <summary>Description lisible de l'anomalie constatée.</summary>
    internal string Message { get; }
    /// <summary>Action appliquée au contenu ou au modèle à la suite de l'anomalie.</summary>
    internal string Action { get; }
    /// <summary>Position source temporaire, lorsque celle-ci peut être déterminée.</summary>
    internal int? SourceOffset { get; }
}
