using Xunit;

namespace Coldwire.Rtf2Html.Internal;

public sealed class DirectHtmlFragmentWriterSecurityTests
{
    [Fact]
    public void DirectHtmlFragmentWriter_RendersOnlyAllowedTextStyles()
    {
        using var output = new StringWriter();
        var writer = new DirectHtmlFragmentWriter(output);

        writer.WriteDocumentStart();
        writer.WriteParagraphStart();
        writer.WriteText(
            "texte",
            HtmlTextCharacteristics.Bold | HtmlTextCharacteristics.Italic | HtmlTextCharacteristics.Underline);
        writer.WriteParagraphEnd();
        writer.WriteDocumentEnd();

        Assert.Equal("<p><strong><em><u>texte</u></em></strong></p>", writer.GetResult().Html);
        Assert.DoesNotContain("style=", writer.GetResult().Html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void DirectHtmlFragmentWriter_DiagnosesUnsupportedStyleFlags()
    {
        using var output = new StringWriter();
        var writer = new DirectHtmlFragmentWriter(output);

        writer.WriteDocumentStart();
        writer.WriteParagraphStart();
        writer.WriteText("texte", (HtmlTextCharacteristics)64);
        writer.WriteParagraphEnd();
        writer.WriteDocumentEnd();

        Assert.Equal("<p>texte</p>", writer.GetResult().Html);
        Assert.Contains(writer.Diagnostics, diagnostic =>
            diagnostic.Code == HtmlDiagnosticCode.UnsupportedStyle);
    }

    [Theory]
    [InlineData("https://example.org")]
    [InlineData("http://example.org")]
    [InlineData("/relative/path")]
    [InlineData("/images/photo.png")]
    [InlineData("#section")]
    [InlineData("mailto:test@example.org")]
    public void DirectHtmlFragmentWriter_AcceptsSafeLinkUris(string uri)
    {
        using var output = new StringWriter();
        var writer = new DirectHtmlFragmentWriter(output);

        writer.WriteDocumentStart();
        writer.WriteParagraphStart();
        writer.WriteLinkStart(new HtmlUri(uri, HtmlUriContext.Link));
        writer.WriteText("lien", HtmlTextCharacteristics.None);
        writer.WriteLinkEnd();
        writer.WriteParagraphEnd();
        writer.WriteDocumentEnd();

        Assert.Contains("href=", writer.GetResult().Html);
        Assert.DoesNotContain("<a><a", writer.GetResult().Html);
        Assert.DoesNotContain(writer.Diagnostics, diagnostic =>
            diagnostic.Code == HtmlDiagnosticCode.UnsafeUri);
    }

    [Theory]
    [InlineData("javascript:alert(1)", 0)]
    [InlineData("//example.org/x", 0)]
    [InlineData("relative path", 0)]
    [InlineData("mailto:test@example.org", 1)]
    [InlineData("data:image/png;base64,AAAA", 1)]
    [InlineData("blob:https://example.org/id", 1)]
    [InlineData("file:///tmp/x", 1)]
    public void DirectHtmlFragmentWriter_RejectsUnsafeUris(string uri, int contextValue)
    {
        var context = contextValue == 0 ? HtmlUriContext.Link : HtmlUriContext.Image;
        using var output = new StringWriter();
        var writer = new DirectHtmlFragmentWriter(output);

        writer.WriteDocumentStart();
        writer.WriteParagraphStart();
        if (context == HtmlUriContext.Link)
        {
            writer.WriteLinkStart(new HtmlUri(uri, context));
            writer.WriteText("lien", HtmlTextCharacteristics.None);
            writer.WriteLinkEnd();
        }
        else
        {
            writer.WriteImage(new HtmlImage(
                new HtmlUri(uri, context),
                "\" onerror=\""));
        }
        writer.WriteParagraphEnd();
        writer.WriteDocumentEnd();

        Assert.DoesNotContain("<a href=", writer.GetResult().Html);
        Assert.DoesNotContain("<img", writer.GetResult().Html);
    }

    [Fact]
    public void DirectHtmlFragmentWriter_EncodesImageAltTextAndListsTables()
    {
        using var output = new StringWriter();
        var writer = new DirectHtmlFragmentWriter(output);

        writer.WriteDocumentStart();
        writer.WriteListStart(true);
        writer.WriteListItemStart();
        writer.WriteText("item", HtmlTextCharacteristics.None);
        writer.WriteListItemEnd();
        writer.WriteListEnd(true);
        writer.WriteTableStart();
        writer.WriteTableRowStart();
        writer.WriteTableCellStart(true);
        writer.WriteText("titre", HtmlTextCharacteristics.Bold);
        writer.WriteTableCellEnd(true);
        writer.WriteTableRowEnd();
        writer.WriteTableEnd();
        writer.WriteImage(new HtmlImage(
            new HtmlUri("/image.png", HtmlUriContext.Image),
            "\" onerror=\""));
        writer.WriteDocumentEnd();

        var html = writer.GetResult().Html;
        Assert.Contains("<ol><li>item</li></ol>", html);
        Assert.Contains("<table><tr><th><strong>titre</strong></th></tr></table>", html);
        Assert.Contains("alt=\"&quot; onerror=&quot;\"", html);
        Assert.DoesNotContain("onerror=", html.Replace("onerror=&quot;", string.Empty));
    }
}
