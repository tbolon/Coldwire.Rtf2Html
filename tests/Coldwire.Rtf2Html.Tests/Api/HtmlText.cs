using System.Net;
using System.Text.RegularExpressions;

namespace Coldwire.Rtf2Html;

/// <summary>Règle de comparaison du texte définie par la spécification.</summary>
internal static class HtmlText
{
    internal static string Extract(string html) =>
        WebUtility.HtmlDecode(Regex.Replace(html.Replace("<br />", "\n").Replace("</p>", "\n"), "<[^>]*>", string.Empty))
            .Replace('\u00A0', ' ');
}
