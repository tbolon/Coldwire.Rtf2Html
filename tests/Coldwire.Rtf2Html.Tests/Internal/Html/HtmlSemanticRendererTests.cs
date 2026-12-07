using Xunit;

namespace Coldwire.Rtf2Html.Internal;

public sealed class HtmlSemanticRendererTests
{
    [Fact]
    public void HtmlSemanticRenderer_RendersSupportedDocumentAndEscapesEmbeddedHtml()
    {
        using var output = new StringWriter();
        var writer = new DirectHtmlFragmentWriter(output);
        var renderer = new HtmlSemanticRenderer(writer);
        var document = new HtmlDocument(new HtmlBlock[]
        {
            new HtmlHeading(2, new HtmlInline[]
            {
                new HtmlText("Titre"),
            }),
            new HtmlParagraph(new HtmlInline[]
            {
                new HtmlText("<b>safe</b>"),
                new HtmlLineBreak(),
                new HtmlLink(
                    new HtmlUri("https://example.org", HtmlUriContext.Link),
                    new HtmlInline[] { new HtmlText("lien") }),
                new HtmlField("valeur", "source", false),
                new HtmlImage(
                    new HtmlUri("/image.png", HtmlUriContext.Image),
                    "image"),
            }),
            new HtmlList(true, new[]
            {
                new HtmlListItem(new HtmlBlock[]
                {
                    new HtmlParagraph(new HtmlInline[]
                    {
                        new HtmlText("item"),
                    }),
                }),
            }),
            new HtmlTable(new[]
            {
                new HtmlTableRow(new HtmlTableCellBase[]
                {
                    new HtmlTableHeaderCell(new HtmlInline[]
                    {
                        new HtmlText("en-tête"),
                    }),
                }),
            }),
        });

        var result = renderer.Render(document);

        Assert.Contains("<h2>Titre</h2>", result.Html);
        Assert.Contains("&lt;b&gt;safe&lt;/b&gt;", result.Html);
        Assert.Contains("<a href=\"https://example.org\">lien</a>", result.Html);
        Assert.Contains("<ol><li><p>item</p></li></ol>", result.Html);
        Assert.Contains("<table><tr><th>en-tête</th></tr></table>", result.Html);
    }

    [Fact]
    public void HtmlSemanticRenderer_ReportsUnknownSemanticInline()
    {
        using var output = new StringWriter();
        var writer = new DirectHtmlFragmentWriter(output);
        var renderer = new HtmlSemanticRenderer(writer);
        var document = new HtmlDocument(new HtmlBlock[]
        {
            new HtmlParagraph(new HtmlInline[]
            {
                new UnknownInline(),
            }),
        });

        var result = renderer.Render(document);

        Assert.Contains(result.Diagnostics, diagnostic =>
            diagnostic.Code == HtmlDiagnosticCode.UnsupportedTag);
    }

    private sealed class UnknownInline : HtmlInline
    {
    }
}
