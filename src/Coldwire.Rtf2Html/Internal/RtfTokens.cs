namespace Coldwire.Rtf2Html.Internal;

/// <summary>
/// Identifie les catégories de jetons produites par le lexer RTF.
/// </summary>
/// <remarks>
/// Cette classification permet au parser de choisir l'action appropriée.
/// Il n'a pas besoin de réanalyser le texte brut ni la représentation interne de chaque jeton.
/// </remarks>
internal enum RtfTokenKind
{
    GroupStart,
    GroupEnd,
    ControlWord,
    ControlSymbol,
    Text,
    Binary
}

/// <summary>
/// Porte les informations communes à tous les jetons internes du lexer RTF.
/// </summary>
/// <remarks>
/// L'offset est temporaire et sert surtout aux diagnostics.
/// Il ne fait pas partie d'un contrat public.
/// Son unité pourra changer lorsque l'API sera stabilisée.
/// </remarks>
internal abstract class RtfToken
{
    /// <summary>
    /// Initialise un jeton avec sa catégorie et sa position temporaire.
    /// </summary>
    /// <param name="kind">Catégorie du jeton.</param>
    /// <param name="sourceOffset">Position approximative dans la source.</param>
    protected RtfToken(RtfTokenKind kind, int sourceOffset)
    {
        Kind = kind;
        SourceOffset = sourceOffset;
    }

    internal RtfTokenKind Kind { get; }
    internal int SourceOffset { get; }
}

/// <summary>
/// Représente le début d'un groupe RTF.
/// </summary>
/// <remarks>
/// Le début ouvre une portée interne.
/// Les destinations ignorées peuvent être héritées par les sous-groupes jusqu'à leur fermeture correspondante.
/// </remarks>
internal sealed class RtfGroupStartToken : RtfToken
{
    /// <summary>Crée un jeton pour une accolade ouvrante.</summary>
    /// <param name="sourceOffset">Position temporaire de l'accolade.</param>
    public RtfGroupStartToken(int sourceOffset)
        : base(RtfTokenKind.GroupStart, sourceOffset)
    {
    }
}

/// <summary>
/// Représente la fin d'un groupe RTF.
/// </summary>
/// <remarks>
/// Le jeton referme précisément une portée.
/// Sa suite peut encore contenir du texte visible à parser.
/// </remarks>
internal sealed class RtfGroupEndToken : RtfToken
{
    /// <summary>Crée un jeton pour une accolade fermante.</summary>
    /// <param name="sourceOffset">Position temporaire de l'accolade.</param>
    public RtfGroupEndToken(int sourceOffset)
        : base(RtfTokenKind.GroupEnd, sourceOffset)
    {
    }
}

/// <summary>
/// Représente un mot de contrôle RTF avec sa valeur numérique facultative.
/// </summary>
/// <remarks>
/// La valeur demeure null lorsqu'aucun nombre ne suit le mot.
/// Cette distinction évite de confondre un contrôle sans valeur avec une valeur numérique zéro.
/// </remarks>
internal sealed class RtfControlWordToken : RtfToken
{
    /// <summary>
    /// Crée un jeton décrivant un mot de contrôle RTF.
    /// </summary>
    /// <param name="name">Nom alphabétique du contrôle.</param>
    /// <param name="value">Valeur entière facultative.</param>
    /// <param name="sourceOffset">Position temporaire du contrôle.</param>
    public RtfControlWordToken(string name, int? value, int sourceOffset)
        : base(RtfTokenKind.ControlWord, sourceOffset)
    {
        Name = name;
        Value = value;
    }

    internal string Name { get; }
    internal int? Value { get; }
}

/// <summary>
/// Représente un symbole de contrôle RTF ou une apostrophe hexadécimale.
/// </summary>
/// <remarks>
/// Pour <c>\'hh</c>, <see cref="HexValue"/> porte l'octet hexadécimal.
/// Une absence de valeur indique une séquence tronquée ou invalide.
/// Le parser doit produire un diagnostic.
/// </remarks>
internal sealed class RtfControlSymbolToken : RtfToken
{
    /// <summary>
    /// Crée un jeton décrivant un symbole de contrôle RTF.
    /// </summary>
    /// <param name="symbol">Symbole immédiatement après le backslash.</param>
    /// <param name="hexValue">Octet de l'apostrophe hexadécimale, si valide.</param>
    /// <param name="sourceOffset">Position temporaire du symbole.</param>
    public RtfControlSymbolToken(char symbol, int? hexValue, int sourceOffset)
        : base(RtfTokenKind.ControlSymbol, sourceOffset)
    {
        Symbol = symbol;
        HexValue = hexValue;
    }

    internal char Symbol { get; }
    internal int? HexValue { get; }
}

/// <summary>
/// Représente une séquence de texte visible ou indifférenciée lue dans le document RTF.
/// </summary>
/// <remarks>
/// Le texte reste brut à ce niveau.
/// L'application des pages de code, substitutions Unicode et destinations ignorées appartient aux étapes suivantes.
/// </remarks>
internal sealed class RtfTextToken : RtfToken
{
    /// <summary>Crée un jeton contenant du texte brut RTF.</summary>
    /// <param name="text">Texte lu avant le prochain contrôle ou groupe.</param>
    /// <param name="sourceOffset">Position temporaire du texte.</param>
    public RtfTextToken(string text, int sourceOffset)
        : base(RtfTokenKind.Text, sourceOffset)
    {
        Text = text;
    }

    internal string Text { get; }
}

/// <summary>
/// Représente un payload RTF binaire entièrement consommé hors décodage texte.
/// </summary>
/// <remarks>
/// Les octets sont conservés tels quels.
/// Le parser décide s'ils sont omis avec diagnostic.
/// Ils ne sont jamais convertis directement en caractères visibles.
/// </remarks>
internal sealed class RtfBinaryToken : RtfToken
{
    /// <summary>
    /// Crée un jeton contenant un payload RTF binaire.
    /// </summary>
    /// <param name="data">Octets exactement consommés par le <c>\binN</c>.</param>
    /// <param name="sourceOffset">Position temporaire du début du payload.</param>
    public RtfBinaryToken(byte[] data, int sourceOffset)
        : base(RtfTokenKind.Binary, sourceOffset)
    {
        Data = data;
    }

    internal byte[] Data { get; }
}
