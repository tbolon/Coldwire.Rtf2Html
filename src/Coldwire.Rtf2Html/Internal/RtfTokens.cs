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
/// <remarks>
/// Initialise un jeton avec sa catégorie et sa position temporaire.
/// </remarks>
/// <param name="kind">Catégorie du jeton.</param>
/// <param name="sourceOffset">Position approximative dans la source.</param>
internal abstract class RtfToken(RtfTokenKind kind, int sourceOffset)
{
    internal RtfTokenKind Kind { get; } = kind;
    internal int SourceOffset { get; } = sourceOffset;
}

/// <summary>
/// Représente le début d'un groupe RTF.
/// </summary>
/// <remarks>
/// Le début ouvre une portée interne.
/// Les destinations ignorées peuvent être héritées par les sous-groupes jusqu'à leur fermeture correspondante.
/// </remarks>
/// <remarks>Crée un jeton pour une accolade ouvrante.</remarks>
/// <param name="sourceOffset">Position temporaire de l'accolade.</param>
internal sealed class RtfGroupStartToken(int sourceOffset)
    : RtfToken(RtfTokenKind.GroupStart, sourceOffset)
{
}

/// <summary>
/// Représente la fin d'un groupe RTF.
/// </summary>
/// <remarks>
/// Le jeton referme précisément une portée.
/// Sa suite peut encore contenir du texte visible à parser.
/// </remarks>
/// <remarks>Crée un jeton pour une accolade fermante.</remarks>
/// <param name="sourceOffset">Position temporaire de l'accolade.</param>
internal sealed class RtfGroupEndToken(int sourceOffset)
    : RtfToken(RtfTokenKind.GroupEnd, sourceOffset)
{
}

/// <summary>
/// Représente un mot de contrôle RTF avec sa valeur numérique facultative.
/// </summary>
/// <remarks>
/// La valeur demeure null lorsqu'aucun nombre ne suit le mot.
/// Cette distinction évite de confondre un contrôle sans valeur avec une valeur numérique zéro.
/// </remarks>
/// <remarks>
/// Crée un jeton décrivant un mot de contrôle RTF.
/// </remarks>
/// <param name="name">Nom alphabétique du contrôle.</param>
/// <param name="value">Valeur entière facultative.</param>
/// <param name="sourceOffset">Position temporaire du contrôle.</param>
/// <param name="hasOversizedValue">La valeur écrite dépasse un entier et a été écartée.</param>
internal sealed class RtfControlWordToken(string name, int? value, int sourceOffset, bool hasOversizedValue = false)
    : RtfToken(RtfTokenKind.ControlWord, sourceOffset)
{
    internal string Name { get; } = name;
    internal int? Value { get; } = value;
    internal bool HasOversizedValue { get; } = hasOversizedValue;
}

/// <summary>
/// Représente un symbole de contrôle RTF ou une apostrophe hexadécimale.
/// </summary>
/// <remarks>
/// Pour <c>\'hh</c>, <see cref="HexValue"/> porte l'octet hexadécimal.
/// Une absence de valeur indique une séquence tronquée ou invalide.
/// Le parser doit produire un diagnostic.
/// </remarks>
/// <remarks>
/// Crée un jeton décrivant un symbole de contrôle RTF.
/// </remarks>
/// <param name="symbol">Symbole immédiatement après le backslash.</param>
/// <param name="hexValue">Octet de l'apostrophe hexadécimale, si valide.</param>
/// <param name="sourceOffset">Position temporaire du symbole.</param>
internal sealed class RtfControlSymbolToken(char symbol, int? hexValue, int sourceOffset)
    : RtfToken(RtfTokenKind.ControlSymbol, sourceOffset)
{
    internal char Symbol { get; } = symbol;
    internal int? HexValue { get; } = hexValue;
}

/// <summary>
/// Représente une séquence de texte visible ou indifférenciée lue dans le document RTF.
/// </summary>
/// <remarks>
/// Le texte reste brut à ce niveau.
/// L'application des pages de code, substitutions Unicode et destinations ignorées appartient aux étapes suivantes.
/// </remarks>
/// <remarks>Crée un jeton contenant du texte brut RTF.</remarks>
/// <param name="text">Texte lu avant le prochain contrôle ou groupe.</param>
/// <param name="sourceOffset">Position temporaire du texte.</param>
internal sealed class RtfTextToken(string text, int sourceOffset)
    : RtfToken(RtfTokenKind.Text, sourceOffset)
{
    internal string Text { get; } = text;
}

/// <summary>
/// Représente un payload RTF binaire entièrement consommé hors décodage texte.
/// </summary>
/// <remarks>
/// Les octets sont conservés tels quels.
/// Le parser décide s'ils sont omis avec diagnostic.
/// Ils ne sont jamais convertis directement en caractères visibles.
/// </remarks>
/// <remarks>
/// Crée un jeton contenant un payload RTF binaire.
/// </remarks>
/// <param name="data">Octets exactement consommés par le <c>\binN</c>.</param>
/// <param name="sourceOffset">Position temporaire du début du payload.</param>
internal sealed class RtfBinaryToken(byte[] data, int sourceOffset)
    : RtfToken(RtfTokenKind.Binary, sourceOffset)
{
    internal byte[] Data { get; } = data;
}
