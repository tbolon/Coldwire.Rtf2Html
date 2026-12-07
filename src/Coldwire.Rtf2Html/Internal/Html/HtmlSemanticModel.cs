namespace Coldwire.Rtf2Html.Internal;

[Flags]
internal enum HtmlTextCharacteristics
{
    None = 0,
    Bold = 1,
    Italic = 2,
    Underline = 4,
}

internal enum HtmlUriContext
{
    Link,
    Image,
}

/// <summary>
/// Représente une URI HTML typée avec son contexte d'utilisation.
/// </summary>
internal sealed class HtmlUri
{
    internal HtmlUri(string value, HtmlUriContext context)
    {
        Value = value ?? throw new ArgumentNullException(nameof(value));
        Context = context;
    }

    internal string Value { get; }
    internal HtmlUriContext Context { get; }
}

/// <summary>
/// Représente une image sémantique portant une URI et un texte alternatif.
/// </summary>
internal sealed class HtmlImage : HtmlInline
{
    internal HtmlImage(HtmlUri uri, string altText)
    {
        Uri = uri ?? throw new ArgumentNullException(nameof(uri));
        AltText = altText;
    }

    internal HtmlUri Uri { get; }
    internal string AltText { get; }
}

/// <summary>
/// Base des blocs de contenu sémantique sans représentation HTML pré-sérialisée.
/// </summary>
internal abstract class HtmlBlock
{
}

/// <summary>
/// Base des éléments inline sémantiques.
/// </summary>
internal abstract class HtmlInline
{
}

/// <summary>
/// Contient les blocs racines d'un document sémantique.
/// </summary>
internal sealed class HtmlDocument
{
    internal HtmlDocument(IReadOnlyList<HtmlBlock> blocks)
    {
        Blocks = ValidateList(blocks, "blocks");
    }

    internal IReadOnlyList<HtmlBlock> Blocks { get; }

    private static IReadOnlyList<T> ValidateList<T>(IReadOnlyList<T> values, string parameterName)
        where T : class
    {
        if (values is null)
        {
            throw new ArgumentNullException(parameterName);
        }

        var copy = new T[values.Count];
        for (var index = 0; index < values.Count; index++)
        {
            if (values[index] is null)
            {
                throw new ArgumentException("A list cannot contain null elements.", parameterName);
            }

            copy[index] = values[index];
        }

        return Array.AsReadOnly(copy);
    }
}

/// <summary>
/// Représente un paragraphe de contenu inline.
/// </summary>
internal sealed class HtmlParagraph : HtmlBlock
{
    internal HtmlParagraph(IReadOnlyList<HtmlInline> inlines)
    {
        Inlines = CopyInlines(inlines);
    }

    internal IReadOnlyList<HtmlInline> Inlines { get; }

    internal static IReadOnlyList<HtmlInline> CopyInlines(IReadOnlyList<HtmlInline> values)
    {
        if (values is null)
        {
            throw new ArgumentNullException(nameof(values));
        }

        var copy = new HtmlInline[values.Count];
        for (var index = 0; index < values.Count; index++)
        {
            if (values[index] is null)
            {
                throw new ArgumentException("A list cannot contain null elements.", nameof(values));
            }

            copy[index] = values[index];
        }

        return Array.AsReadOnly(copy);
    }
}

/// <summary>
/// Représente un titre dont le niveau est compris entre un et six.
/// </summary>
internal sealed class HtmlHeading : HtmlBlock
{
    internal HtmlHeading(int level, IReadOnlyList<HtmlInline> inlines)
    {
        if (level < 1 || level > 6)
        {
            throw new ArgumentOutOfRangeException(nameof(level));
        }

        Level = level;
        Inlines = HtmlParagraph.CopyInlines(inlines);
    }

    internal int Level { get; }
    internal IReadOnlyList<HtmlInline> Inlines { get; }
}

/// <summary>
/// Représente un saut de ligne explicite.
/// </summary>
internal sealed class HtmlLineBreak : HtmlInline
{
}

/// <summary>
/// Représente du texte visible déjà décodé.
/// </summary>
internal sealed class HtmlText : HtmlInline
{
    internal HtmlText(string text)
    {
        Text = text ?? throw new ArgumentNullException(nameof(text));
    }

    internal string Text { get; }
}

/// <summary>
/// Applique des caractéristiques autorisées à une liste d'inlines.
/// </summary>
internal sealed class HtmlRun : HtmlInline
{
    internal HtmlRun(IReadOnlyList<HtmlInline> inlines, HtmlTextCharacteristics characteristics)
    {
        Inlines = HtmlParagraph.CopyInlines(inlines);
        Characteristics = characteristics;
    }

    internal IReadOnlyList<HtmlInline> Inlines { get; }
    internal HtmlTextCharacteristics Characteristics { get; }
}

/// <summary>
/// Représente un lien sémantique portant une URI.
/// </summary>
internal sealed class HtmlLink : HtmlInline
{
    internal HtmlLink(HtmlUri uri, IReadOnlyList<HtmlInline> inlines)
    {
        Uri = uri ?? throw new ArgumentNullException(nameof(uri));
        Inlines = HtmlParagraph.CopyInlines(inlines);
    }

    internal HtmlUri Uri { get; }
    internal IReadOnlyList<HtmlInline> Inlines { get; }
}

/// <summary>
/// Représente une liste ordonnée ou non ordonnée.
/// </summary>
internal sealed class HtmlList : HtmlBlock
{
    internal HtmlList(bool isOrdered, IReadOnlyList<HtmlListItem> items)
    {
        if (items is null)
        {
            throw new ArgumentNullException(nameof(items));
        }

        var copy = new HtmlListItem[items.Count];
        for (var index = 0; index < items.Count; index++)
        {
            if (items[index] is null)
            {
                throw new ArgumentException("A list cannot contain null elements.", nameof(items));
            }

            copy[index] = items[index];
        }

        IsOrdered = isOrdered;
        Items = Array.AsReadOnly(copy);
    }

    internal bool IsOrdered { get; }
    internal IReadOnlyList<HtmlListItem> Items { get; }
}

/// <summary>
/// Représente un élément de liste contenant des blocs sémantiques.
/// </summary>
internal sealed class HtmlListItem : HtmlBlock
{
    internal HtmlListItem(IReadOnlyList<HtmlBlock> blocks)
    {
        if (blocks is null)
        {
            throw new ArgumentNullException(nameof(blocks));
        }

        var copy = new HtmlBlock[blocks.Count];
        for (var index = 0; index < blocks.Count; index++)
        {
            if (blocks[index] is null)
            {
                throw new ArgumentException("A list cannot contain null elements.", nameof(blocks));
            }

            copy[index] = blocks[index];
        }

        Blocks = Array.AsReadOnly(copy);
    }

    internal IReadOnlyList<HtmlBlock> Blocks { get; }
}

/// <summary>
/// Représente une table simple composée de lignes.
/// </summary>
internal sealed class HtmlTable : HtmlBlock
{
    internal HtmlTable(IReadOnlyList<HtmlTableRow> rows)
    {
        if (rows is null)
        {
            throw new ArgumentNullException(nameof(rows));
        }

        var copy = new HtmlTableRow[rows.Count];
        for (var index = 0; index < rows.Count; index++)
        {
            if (rows[index] is null)
            {
                throw new ArgumentException("A list cannot contain null elements.", nameof(rows));
            }

            copy[index] = rows[index];
        }

        Rows = Array.AsReadOnly(copy);
    }

    internal IReadOnlyList<HtmlTableRow> Rows { get; }
}

/// <summary>
/// Représente une ligne de table.
/// </summary>
internal sealed class HtmlTableRow : HtmlBlock
{
    internal HtmlTableRow(IReadOnlyList<HtmlTableCellBase> cells)
    {
        if (cells is null)
        {
            throw new ArgumentNullException(nameof(cells));
        }

        var copy = new HtmlTableCellBase[cells.Count];
        for (var index = 0; index < cells.Count; index++)
        {
            if (cells[index] is null)
            {
                throw new ArgumentException("A list cannot contain null elements.", nameof(cells));
            }

            copy[index] = cells[index];
        }

        Cells = Array.AsReadOnly(copy);
    }

    internal IReadOnlyList<HtmlTableCellBase> Cells { get; }
}

/// <summary>
/// Base commune des cellules de table.
/// </summary>
internal abstract class HtmlTableCellBase : HtmlBlock
{
    internal HtmlTableCellBase(IReadOnlyList<HtmlInline> inlines)
    {
        Inlines = HtmlParagraph.CopyInlines(inlines);
    }

    internal IReadOnlyList<HtmlInline> Inlines { get; }
}

/// <summary>
/// Représente une cellule d'en-tête de table.
/// </summary>
internal sealed class HtmlTableHeaderCell : HtmlTableCellBase
{
    internal HtmlTableHeaderCell(IReadOnlyList<HtmlInline> inlines)
        : base(inlines)
    {
    }
}

/// <summary>
/// Représente une cellule de données de table.
/// </summary>
internal sealed class HtmlTableCell : HtmlTableCellBase
{
    internal HtmlTableCell(IReadOnlyList<HtmlInline> inlines)
        : base(inlines)
    {
    }
}

internal sealed class HtmlField : HtmlInline
{
    internal HtmlField(string visibleText, string sourceCode, bool replacementApplied)
    {
        VisibleText = visibleText ?? throw new ArgumentNullException(nameof(visibleText));
        SourceCode = sourceCode;
        ReplacementApplied = replacementApplied;
    }

    internal string VisibleText { get; }
    internal string SourceCode { get; }
    internal bool ReplacementApplied { get; }
}
