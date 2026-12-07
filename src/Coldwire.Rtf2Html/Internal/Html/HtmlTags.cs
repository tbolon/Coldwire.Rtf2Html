namespace Coldwire.Rtf2Html.Internal;

/// <summary>
/// Représente une balise HTML interne avec son nom, son ouvrant et son fermant.
/// </summary>
internal readonly struct HtmlTag
{
    internal HtmlTag(string name, string open, string close)
        : this(name, open, close, string.Empty)
    {
    }

    internal HtmlTag(string name, string open, string close, string empty)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
        Open = open ?? throw new ArgumentNullException(nameof(open));
        Close = close ?? throw new ArgumentNullException(nameof(close));
        Empty = empty ?? throw new ArgumentNullException(nameof(empty));
    }

    internal string Name { get; }

    internal string Open { get; }

    internal string Close { get; }

    internal string Empty { get; }
}

/// <summary>
/// Centralise les chaînes HTML constantes autorisées par le writer direct.
/// </summary>
/// <remarks>
/// Les propriétés sont internes, immuables et ne doivent contenir aucune chaîne HTML brute dynamique.
/// </remarks>
internal static class HtmlTags
{
    internal static HtmlTag Paragraph { get; } = new("Paragraph", "<p>", "</p>");
    internal static HtmlTag Heading1 { get; } = new("Heading1", "<h1>", "</h1>");
    internal static HtmlTag Heading2 { get; } = new("Heading2", "<h2>", "</h2>");
    internal static HtmlTag Heading3 { get; } = new("Heading3", "<h3>", "</h3>");
    internal static HtmlTag Heading4 { get; } = new("Heading4", "<h4>", "</h4>");
    internal static HtmlTag Heading5 { get; } = new("Heading5", "<h5>", "</h5>");
    internal static HtmlTag Heading6 { get; } = new("Heading6", "<h6>", "</h6>");
    internal static HtmlTag Strong { get; } = new("Strong", "<strong>", "</strong>");
    internal static HtmlTag Emphasis { get; } = new("Emphasis", "<em>", "</em>");
    internal static HtmlTag Underline { get; } = new("Underline", "<u>", "</u>");
    internal static HtmlTag Link { get; } = new("Link", "<a>", "</a>");
    internal static HtmlTag OrderedList { get; } = new("OrderedList", "<ol>", "</ol>");
    internal static HtmlTag UnorderedList { get; } = new("UnorderedList", "<ul>", "</ul>");
    internal static HtmlTag ListItem { get; } = new("ListItem", "<li>", "</li>");
    internal static HtmlTag Table { get; } = new("Table", "<table>", "</table>");
    internal static HtmlTag TableRow { get; } = new("TableRow", "<tr>", "</tr>");
    internal static HtmlTag TableHeaderCell { get; } = new("TableHeaderCell", "<th>", "</th>");
    internal static HtmlTag TableCell { get; } = new("TableCell", "<td>", "</td>");

    internal static HtmlTag LineBreak { get; } = new("LineBreak", string.Empty, string.Empty, "<br />");

    internal static HtmlTag GetHeading(int level)
    {
        return level switch
        {
            1 => Heading1,
            2 => Heading2,
            3 => Heading3,
            4 => Heading4,
            5 => Heading5,
            6 => Heading6,
            _ => throw new ArgumentOutOfRangeException(nameof(level)),
        };
    }
}
