using Xunit;

namespace Coldwire.Rtf2Html.Internal;

public sealed class HtmlSemanticSafetyTests
{
    [Fact]
    public void DirectHtmlFragmentWriter_RejectsMismatchedAndUnexpectedEnds()
    {
        using var output = new StringWriter();
        var writer = new DirectHtmlFragmentWriter(output);

        writer.WriteDocumentStart();
        writer.WriteParagraphStart();
        writer.WriteTableEnd();
        writer.WriteParagraphEnd();
        writer.WriteDocumentEnd();

        var result = writer.GetResult();
        Assert.DoesNotContain("<table", result.Html);
        Assert.Contains(result.Diagnostics, diagnostic =>
            diagnostic.Code == HtmlDiagnosticCode.MalformedSemanticTree);
    }

    [Fact]
    public void DirectHtmlFragmentWriter_RejectsUnsafeLinkWithoutDisturbingParentStack()
    {
        using var output = new StringWriter();
        var writer = new DirectHtmlFragmentWriter(output);

        writer.WriteDocumentStart();
        writer.WriteParagraphStart();
        writer.WriteLinkStart(new HtmlUri("javascript:alert(1)", HtmlUriContext.Link));
        writer.WriteText("lien", HtmlTextCharacteristics.None);
        writer.WriteLinkEnd();
        writer.WriteParagraphEnd();
        writer.WriteDocumentEnd();

        Assert.Equal("<p>lien</p>", writer.GetResult().Html);
        Assert.Contains(writer.Diagnostics, diagnostic =>
            diagnostic.Code == HtmlDiagnosticCode.UnsafeUri);
    }

    [Fact]
    public void DirectHtmlFragmentWriter_RendersEncapsulatedHtmlAsLiteralText()
    {
        using var output = new StringWriter();
        var writer = new DirectHtmlFragmentWriter(output);

        writer.WriteDocumentStart();
        writer.WriteParagraphStart();
        writer.WriteText("<script>alert(1)</script>", HtmlTextCharacteristics.None);
        writer.WriteParagraphEnd();
        writer.WriteDocumentEnd();

        var html = writer.GetResult().Html;
        Assert.Equal("<p>&lt;script&gt;alert(1)&lt;/script&gt;</p>", html);
        Assert.DoesNotContain("<script>", html);
    }

    [Fact]
    public void DirectHtmlFragmentWriter_ClosesOpenTagsAtDocumentEnd()
    {
        using var output = new StringWriter();
        var writer = new DirectHtmlFragmentWriter(output);

        writer.WriteDocumentStart();
        writer.WriteParagraphStart();
        writer.WriteText("texte", HtmlTextCharacteristics.None);
        writer.WriteDocumentEnd();

        Assert.Equal("<p>texte</p>", writer.GetResult().Html);
    }

    [Fact]
    public void DirectHtmlFragmentWriter_TextDirectlyUnderTableIsMalformed()
    {
        using var output = new StringWriter();
        var writer = new DirectHtmlFragmentWriter(output);

        writer.WriteDocumentStart();
        writer.WriteTableStart();
        writer.WriteText("texte", HtmlTextCharacteristics.None);
        writer.WriteTableEnd();
        writer.WriteDocumentEnd();

        Assert.DoesNotContain("texte", writer.GetResult().Html);
        Assert.Contains(writer.Diagnostics, diagnostic =>
            diagnostic.Code == HtmlDiagnosticCode.MalformedSemanticTree);
    }

    [Fact]
    public void DirectHtmlFragmentWriter_DocumentEndDiagnosesUnclosedTags()
    {
        using var output = new StringWriter();
        var writer = new DirectHtmlFragmentWriter(output);

        writer.WriteDocumentStart();
        writer.WriteParagraphStart();
        writer.WriteText("texte", HtmlTextCharacteristics.None);
        writer.WriteDocumentEnd();

        Assert.Contains(writer.Diagnostics, diagnostic =>
            diagnostic.Code == HtmlDiagnosticCode.MalformedSemanticTree);
    }
}
