using Coldwire.Rtf2Html.Internal;

namespace Coldwire.Rtf2Html;

/// <summary>
/// Convertit du RTF en fragment HTML.
/// </summary>
public static class RtfConverter
{
    /// <summary>
    /// Convertit un document RTF en fragment HTML, accompagné des diagnostics des dégradations.
    /// </summary>
    /// <param name="rtf">Document RTF. Une chaîne vide donne un fragment vide.</param>
    /// <returns>Le fragment HTML et les diagnostics.</returns>
    /// <remarks>Les appels simultanés sont sûrs.</remarks>
    /// <exception cref="ArgumentNullException"><paramref name="rtf"/> est null.</exception>
    /// <exception cref="RtfConversionException">La source n'est pas du RTF ou dépasse une limite de protection.</exception>
    public static RtfConversionResult ToHtml(string rtf)
    {
        if (rtf == null) throw new ArgumentNullException(nameof(rtf));

        return rtf.Length == 0
            ? new RtfConversionResult(string.Empty, Array.AsReadOnly(Array.Empty<RtfDiagnostic>()))
            : RtfHtmlConverter.Convert(rtf);
    }
}
