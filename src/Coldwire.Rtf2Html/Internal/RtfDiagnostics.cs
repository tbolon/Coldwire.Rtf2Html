namespace Coldwire.Rtf2Html.Internal;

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
        Code = code;
        Message = message;
        Action = action;
        SourceOffset = sourceOffset;
    }

    /// <summary>Code stable permettant de catégoriser l'anomalie.</summary>
    internal string Code { get; }
    /// <summary>Description lisible de l'anomalie constatée.</summary>
    internal string Message { get; }
    /// <summary>Action appliquée au contenu ou au modèle à la suite de l'anomalie.</summary>
    internal string Action { get; }
    /// <summary>Position source temporaire, lorsque celle-ci peut être déterminée.</summary>
    internal int? SourceOffset { get; }
}
