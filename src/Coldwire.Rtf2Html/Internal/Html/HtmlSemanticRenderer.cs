namespace Coldwire.Rtf2Html.Internal;

internal sealed class HtmlSemanticRenderer
{
    private readonly IHtmlFragmentWriter _writer;
    private readonly List<HtmlDiagnostic> _diagnostics = new();

    internal HtmlSemanticRenderer(IHtmlFragmentWriter writer)
    {
        _writer = writer ?? throw new ArgumentNullException(nameof(writer));
    }

    internal HtmlFragmentResult Render(HtmlDocument document)
    {
        if (document is null)
        {
            throw new ArgumentNullException(nameof(document));
        }

        _writer.WriteDocumentStart();

        foreach (var block in document.Blocks)
        {
            RenderBlock(block);
        }

        _writer.WriteDocumentEnd();

        var writerResult = _writer.GetResult();
        var merged = new List<HtmlDiagnostic>();
        merged.AddRange(writerResult.Diagnostics);
        merged.AddRange(_diagnostics);
        return new HtmlFragmentResult(writerResult.Html, merged);
    }

    private void RenderBlock(HtmlBlock block)
    {
        switch (block)
        {
            case HtmlParagraph paragraph:
                _writer.WriteParagraphStart();
                foreach (var inline in paragraph.Inlines)
                {
                    RenderInline(inline, HtmlTextCharacteristics.None);
                }
                _writer.WriteParagraphEnd();
                break;

            case HtmlHeading heading:
                _writer.WriteHeadingStart(heading.Level);
                foreach (var inline in heading.Inlines)
                {
                    RenderInline(inline, HtmlTextCharacteristics.None);
                }
                _writer.WriteHeadingEnd(heading.Level);
                break;

            case HtmlList list:
                _writer.WriteListStart(list.IsOrdered);
                foreach (var item in list.Items)
                {
                    _writer.WriteListItemStart();
                    foreach (var itemBlock in item.Blocks)
                    {
                        RenderBlock(itemBlock);
                    }
                    _writer.WriteListItemEnd();
                }
                _writer.WriteListEnd(list.IsOrdered);
                break;

            case HtmlTable table:
                _writer.WriteTableStart();
                foreach (var row in table.Rows)
                {
                    _writer.WriteTableRowStart();
                    foreach (var cell in row.Cells)
                    {
                        var isHeader = cell is HtmlTableHeaderCell;
                        _writer.WriteTableCellStart(isHeader);
                        foreach (var inline in cell.Inlines)
                        {
                            RenderInline(inline, HtmlTextCharacteristics.None);
                        }
                        _writer.WriteTableCellEnd(isHeader);
                    }
                    _writer.WriteTableRowEnd();
                }
                _writer.WriteTableEnd();
                break;

            case HtmlListItem:
                AddUnsupportedTag(block.GetType().Name);
                break;

            default:
                AddUnsupportedTag(block.GetType().Name);
                break;
        }
    }

    private void RenderInline(HtmlInline inline, HtmlTextCharacteristics inheritedCharacteristics)
    {
        switch (inline)
        {
            case HtmlText text:
                _writer.WriteText(text.Text, inheritedCharacteristics);
                break;

            case HtmlLineBreak:
                _writer.WriteLineBreak();
                break;

            case HtmlRun run:
                var characteristics = inheritedCharacteristics | run.Characteristics;
                foreach (var child in run.Inlines)
                {
                    RenderInline(child, characteristics);
                }
                break;

            case HtmlLink link:
                _writer.WriteLinkStart(link.Uri);
                foreach (var child in link.Inlines)
                {
                    RenderInline(child, inheritedCharacteristics);
                }
                _writer.WriteLinkEnd();
                break;

            case HtmlField field:
                if (field.ReplacementApplied)
                {
                    _diagnostics.Add(new HtmlDiagnostic(
                        HtmlDiagnosticSeverity.Warning,
                        HtmlDiagnosticCode.FieldReplacementApplied,
                        "Le résultat visible d'un champ a été remplacé.",
                        "Le texte de remplacement est écrit.",
                        HtmlDiagnosticConstruction.Field,
                        null));
                    _writer.WriteDiagnosticReplacement(field.VisibleText);
                }
                else
                {
                    _writer.WriteText(field.VisibleText, inheritedCharacteristics);
                }
                break;

            case HtmlImage image:
                _writer.WriteImage(image);
                break;

            default:
                AddUnsupportedTag(inline.GetType().Name);
                break;
        }
    }

    private void AddUnsupportedTag(string typeName)
    {
        _diagnostics.Add(new HtmlDiagnostic(
            HtmlDiagnosticSeverity.Warning,
            HtmlDiagnosticCode.UnsupportedTag,
            "Type sémantique non pris en charge : " + typeName,
            "Le type est ignoré.",
            HtmlDiagnosticConstruction.Tag,
            null));
    }
}
