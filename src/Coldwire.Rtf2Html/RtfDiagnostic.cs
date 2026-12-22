namespace Coldwire.Rtf2Html;

/// <summary>
/// Sévérité d'un diagnostic. Les valeurs numériques suivent la gravité : <c>Severity &gt;= Warning</c> écarte les <see cref="Info"/>.
/// </summary>
public enum RtfDiagnosticSeverity
{
    /// <summary>Mise en forme ignorée ; le texte visible est intact.</summary>
    Info = 0,

    /// <summary>Perte récupérable.</summary>
    Warning = 1,

    /// <summary>Dégradation plus grave.</summary>
    Error = 2,
}

/// <summary>
/// Famille stable d'anomalie.
/// </summary>
public enum RtfDiagnosticCode
{
    /// <summary>Construction non prise en charge.</summary>
    UnsupportedConstruction,

    /// <summary>Texte remplacé ou omis.</summary>
    TextDegradation,

    /// <summary>Groupe non fermé.</summary>
    UnbalancedGroup,

    /// <summary>Page de code ou jeu de caractères non décodé.</summary>
    UnknownCodePage,

    /// <summary>Mise en forme ou structure ignorée dont le texte visible est conservé.</summary>
    IgnoredFormatting,
}

/// <summary>
/// Zone générale du document RTF concernée.
/// </summary>
public enum RtfDiagnosticConstruction
{
    /// <summary>Mot de contrôle.</summary>
    ControlWord,

    /// <summary>Symbole de contrôle.</summary>
    ControlSymbol,

    /// <summary>Groupe.</summary>
    Group,

    /// <summary>Données binaires.</summary>
    Binary,

    /// <summary>Caractère Unicode.</summary>
    Unicode,

    /// <summary>Page de code.</summary>
    CodePage,

    /// <summary>Lecture de la source.</summary>
    Stream,

    /// <summary>Texte.</summary>
    Text,
}

/// <summary>
/// Décrit une perte locale, un remplacement ou une construction ignorée.
/// </summary>
/// <remarks>Un diagnostic ne signifie pas que la conversion a échoué.</remarks>
public sealed class RtfDiagnostic
{
    internal RtfDiagnostic(
        RtfDiagnosticSeverity severity,
        RtfDiagnosticCode code,
        string message,
        string action,
        RtfDiagnosticConstruction construction,
        int? sourceOffset,
        int occurrences = 1)
    {
        Severity = severity;
        Code = code;
        Message = message;
        Action = action;
        Construction = construction;
        SourceOffset = sourceOffset;
        Occurrences = occurrences;
    }

    /// <summary>Sévérité.</summary>
    public RtfDiagnosticSeverity Severity { get; }

    /// <summary>Famille stable de l'anomalie.</summary>
    public RtfDiagnosticCode Code { get; }

    /// <summary>Description lisible, non contractuelle.</summary>
    public string Message { get; }

    /// <summary>Action appliquée, non contractuelle.</summary>
    public string Action { get; }

    /// <summary>Zone du document concernée.</summary>
    public RtfDiagnosticConstruction Construction { get; }

    /// <summary>Position indicative depuis le début de la source, lorsqu'elle est connue.</summary>
    public int? SourceOffset { get; }

    /// <summary>
    /// Nombre d'occurrences regroupées dans ce diagnostic, 1 pour un diagnostic unitaire.
    /// Seuls les diagnostics <see cref="RtfDiagnosticSeverity.Info"/> sont regroupés, par construction et par document ;
    /// <see cref="SourceOffset"/> désigne alors la première occurrence.
    /// </summary>
    public int Occurrences { get; }
}
