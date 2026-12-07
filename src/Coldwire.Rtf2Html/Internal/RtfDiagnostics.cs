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
/// <remarks>
/// Initialise un diagnostic structuré avec sa sévérité, son code large et sa construction.
/// </remarks>
/// <param name="severity">Sévérité du diagnostic.</param>
/// <param name="code">Code large stable.</param>
/// <param name="message">Description lisible de l'anomalie.</param>
/// <param name="action">Action appliquée au contenu ou au modèle.</param>
/// <param name="construction">Zone générale du modèle concernée.</param>
/// <param name="sourceOffset">Position source temporaire, lorsqu'elle est disponible.</param>
internal sealed class RtfDiagnostic(
    RtfDiagnosticSeverity severity,
    RtfDiagnosticCode code,
    string message,
    string action,
    RtfDiagnosticConstruction construction,
    int? sourceOffset)
{

    /// <summary>Sévérité du diagnostic structuré.</summary>
    internal RtfDiagnosticSeverity Severity { get; } = severity;
    /// <summary>Code large du diagnostic structuré.</summary>
    internal RtfDiagnosticCode Code { get; } = code;
    /// <summary>Zone générale du modèle RTF concernée.</summary>
    internal RtfDiagnosticConstruction Construction { get; } = construction;
    /// <summary>Description lisible de l'anomalie constatée.</summary>
    internal string Message { get; } = message;
    /// <summary>Action appliquée au contenu ou au modèle à la suite de l'anomalie.</summary>
    internal string Action { get; } = action;
    /// <summary>Position source temporaire, lorsque celle-ci peut être déterminée.</summary>
    internal int? SourceOffset { get; } = sourceOffset;
}
