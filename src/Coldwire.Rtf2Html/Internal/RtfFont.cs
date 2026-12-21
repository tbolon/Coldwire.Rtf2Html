namespace Coldwire.Rtf2Html.Internal;

/// <summary>
/// Déclaration d'une police de la table <c>\fonttbl</c>, limitée à ce qui fixe son encodage.
/// </summary>
internal sealed class RtfFont
{
    internal int? Charset { get; set; }

    internal int? CodePage { get; set; }

    /// <summary>Page de code d'un <c>\fcharsetN</c>, ou null si le jeu n'est pas décodé.</summary>
    internal static int? CodePageOfCharset(int charset) => charset switch
    {
        2 => 1252, // Symbol : les puces restent lisibles.
        77 => 10000,
        128 => 932,
        129 => 949,
        130 => 1361,
        134 => 936,
        136 => 950,
        161 => 1253,
        162 => 1254,
        163 => 1258,
        177 => 1255,
        178 => 1256,
        186 => 1257,
        204 => 1251,
        222 => 874,
        238 => 1250,
        254 => 437,
        _ => null,
    };
}
