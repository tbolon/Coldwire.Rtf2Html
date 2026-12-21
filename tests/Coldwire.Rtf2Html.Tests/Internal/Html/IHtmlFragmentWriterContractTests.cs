using Xunit;

namespace Coldwire.Rtf2Html.Internal;

public sealed class IHtmlFragmentWriterContractTests
{
    [Fact]
    public void IHtmlFragmentWriter_HasNoRawHtmlOrDocumentParameters()
    {
        Assert.NotNull(typeof(IHtmlFragmentWriter));

        foreach (var method in typeof(IHtmlFragmentWriter).GetMethods())
        {
            Assert.DoesNotContain(method.GetParameters(), parameter =>
                parameter.ParameterType == typeof(HtmlDocument) ||
                parameter.ParameterType == typeof(string) && parameter.Name is "html");
        }

        Assert.DoesNotContain(typeof(IHtmlFragmentWriter).GetMethods(),
            method => method.Name.IndexOf("WriteRaw", StringComparison.OrdinalIgnoreCase) >= 0);
    }

    [Fact]
    public void IHtmlFragmentWriter_CanBeCapturedByAConcreteImplementation()
    {
        IHtmlFragmentWriter writer = new CapturingHtmlFragmentWriter();
        writer.WriteDocumentStart();
        writer.WriteParagraphStart();
        writer.WriteText("texte", HtmlTextCharacteristics.None);
        writer.WriteParagraphEnd();
        writer.WriteDocumentEnd();

        Assert.Equal(5, ((CapturingHtmlFragmentWriter)writer).CallCount);
    }

    private sealed class CapturingHtmlFragmentWriter : IHtmlFragmentWriter
    {
        internal int CallCount { get; private set; }

        public HtmlFragmentResult GetResult()
        {
            return new HtmlFragmentResult(string.Empty, Array.Empty<HtmlDiagnostic>());
        }

        public void WriteDocumentStart() => CallCount++;
        public void WriteDocumentEnd() => CallCount++;
        public void WriteParagraphStart() => CallCount++;
        public void WriteParagraphEnd() => CallCount++;
        public void WriteHeadingStart(int level) => CallCount++;
        public void WriteHeadingEnd(int level) => CallCount++;
        public void WriteText(string text, HtmlTextCharacteristics characteristics) => CallCount++;
        public void WriteLineBreak() => CallCount++;
        public void WriteLinkStart(HtmlUri uri) => CallCount++;
        public void WriteLinkEnd() => CallCount++;
        public void WriteListStart(bool isOrdered) => CallCount++;
        public void WriteListEnd(bool isOrdered) => CallCount++;
        public void WriteListItemStart() => CallCount++;
        public void WriteListItemEnd() => CallCount++;
        public void WriteTableStart() => CallCount++;
        public void WriteTableEnd() => CallCount++;
        public void WriteTableRowStart() => CallCount++;
        public void WriteTableRowEnd() => CallCount++;
        public void WriteTableCellStart(bool isHeader) => CallCount++;
        public void WriteTableCellEnd(bool isHeader) => CallCount++;
        public void WriteImage(HtmlImage image) => CallCount++;
        public void WriteDiagnosticReplacement(string replacement) => CallCount++;
    }
}
