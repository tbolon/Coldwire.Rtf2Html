using System.Text;
using Xunit;

namespace Coldwire.Rtf2Html.Internal;

public sealed class DirectHtmlFragmentWriterTextTests
{
    [Fact]
    public void DirectHtmlFragmentWriter_RendersParagraphAndText()
    {
        var output = new StringBuilder();
        using var textWriter = new StringWriter(output);
        var writer = new DirectHtmlFragmentWriter(textWriter);

        writer.WriteDocumentStart();
        writer.WriteParagraphStart();
        writer.WriteText("&<>", HtmlTextCharacteristics.None);
        writer.WriteParagraphEnd();
        writer.WriteDocumentEnd();

        Assert.Equal("<p>&amp;&lt;&gt;</p>", writer.GetResult().Html);
    }

    [Theory]
    [InlineData(1, "h1")]
    [InlineData(2, "h2")]
    [InlineData(3, "h3")]
    [InlineData(4, "h4")]
    [InlineData(5, "h5")]
    [InlineData(6, "h6")]
    public void DirectHtmlFragmentWriter_RendersHeadingsAndLineBreak(int level, string tag)
    {
        using var textWriter = new StringWriter();
        var writer = new DirectHtmlFragmentWriter(textWriter);

        writer.WriteDocumentStart();
        writer.WriteHeadingStart(level);
        writer.WriteText("\"apostrophe'", HtmlTextCharacteristics.None);
        writer.WriteLineBreak();
        writer.WriteHeadingEnd(level);
        writer.WriteDocumentEnd();

        Assert.Equal($"<{tag}>\"apostrophe'<br /></{tag}>", writer.GetResult().Html);
    }

    [Fact]
    public void DirectHtmlFragmentWriter_ReplacesInvalidTextAndKeepsWriterOpen()
    {
        var trackingWriter = new TrackingTextWriter();
        var writer = new DirectHtmlFragmentWriter(trackingWriter);

        writer.WriteDocumentStart();
        writer.WriteParagraphStart();
        writer.WriteText("a\u0000\uD800z", HtmlTextCharacteristics.None);
        writer.WriteParagraphEnd();
        writer.WriteDocumentEnd();

        Assert.Equal("<p>a��z</p>", writer.GetResult().Html);
        Assert.Contains(writer.Diagnostics, diagnostic =>
            diagnostic.Code == HtmlDiagnosticCode.InvalidTextCharacter);
        Assert.False(trackingWriter.IsDisposed);
    }

    private sealed class TrackingTextWriter : StringWriter
    {
        internal bool IsDisposed { get; private set; }

        protected override void Dispose(bool disposing)
        {
            IsDisposed = true;
            base.Dispose(disposing);
        }
    }
}
