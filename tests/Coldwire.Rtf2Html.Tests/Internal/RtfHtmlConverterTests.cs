using System.Text;
using Xunit;

namespace Coldwire.Rtf2Html.Internal;

public sealed class RtfHtmlConverterTests
{
    private static string Html(string rtf) => RtfHtmlConverter.Convert(rtf).Html;

    [Theory]
    [InlineData(@"{\rtf1 a\par b}", "<p>a</p><p>b</p>")]
    [InlineData(@"{\rtf1 a\par b\par}", "<p>a</p><p>b</p>")]
    [InlineData(@"{\rtf1 a\par\par b\par}", "<p>a</p><p><br /></p><p>b</p>")]
    [InlineData(@"{\rtf1 a\par\par}", "<p>a</p><p><br /></p>")]
    [InlineData("{\\rtf1 a\\\nb}", "<p>a</p><p>b</p>")]
    [InlineData(@"{\rtf1 a\sect b\page c}", "<p>a</p><p>b</p><p>c</p>")]
    [InlineData(@"{\rtf1 a\line b}", "<p>a<br />b</p>")]
    [InlineData(@"{\rtf1 a\pard\tab b}", "<p>a\u00A0\u00A0\u00A0\u00A0b</p>")]
    [InlineData(@"{\rtf1 a\cell b\row}", "<p>a\u00A0\u00A0\u00A0\u00A0b<br /></p>")]
    [InlineData(@"{\rtf1 <a & b>}", "<p>&lt;a &amp; b&gt;</p>")]
    [InlineData(@"{\rtf1}", "")]
    public void ConvertsParagraphsAndBreaks(string rtf, string expected)
    {
        Assert.Equal(expected, Html(rtf));
    }

    [Theory]
    [InlineData(@"{\rtf1 a\b b\b0 c}", "<p>a<strong>b</strong>c</p>")]
    [InlineData(@"{\rtf1\i a\i0 b}", "<p><em>a</em>b</p>")]
    [InlineData(@"{\rtf1\ul a\ulnone b\ul c\ul0 d}", "<p><u>a</u>b<u>c</u>d</p>")]
    [InlineData(@"{\rtf1\b\i\ul a\plain b}", "<p><strong><em><u>a</u></em></strong>b</p>")]
    [InlineData(@"{\rtf1\b a{\i b{\b0 c}d}e}", "<p><strong>a</strong><strong><em>b</em></strong><em>c</em><strong><em>d</em></strong><strong>e</strong></p>")]
    [InlineData(@"{\rtf1\b a\par b}", "<p><strong>a</strong></p><p><strong>b</strong></p>")]
    public void ConvertsCharacterStylesAndRestoresThemAtGroupEnd(string rtf, string expected)
    {
        Assert.Equal(expected, Html(rtf));
    }

    [Theory]
    [InlineData(@"{\rtf1\b a\b b{c}\'64\u101?}", "<p><strong>abcde</strong></p>")]
    [InlineData(@"{\rtf1 a{\b0 b}c}", "<p>abc</p>")]
    public void MergesConsecutiveTextOfTheSameStyle(string rtf, string expected)
    {
        Assert.Equal(expected, Html(rtf));
    }

    [Fact]
    public void ReportsDiagnosticsInReadingOrder()
    {
        var result = RtfHtmlConverter.Convert(@"{\rtf1\cf1 a\u1?b\strike c}");

        Assert.Equal("<p>a\uFFFDbc</p>", result.Html);
        Assert.Collection(
            result.Diagnostics,
            diagnostic => Assert.Contains("cf", diagnostic.Message),
            diagnostic => Assert.Equal(RtfDiagnosticCode.TextDegradation, diagnostic.Code),
            diagnostic => Assert.Contains("strike", diagnostic.Message));
    }

    [Fact]
    public void ReportsControlCharacterBeforeALaterSurrogateOfTheSameText()
    {
        var result = RtfHtmlConverter.Convert("{\\rtf1 a\u0001b\ud800c}");

        Assert.Equal("<p>a\uFFFDb\uFFFDc</p>", result.Html);
        Assert.Collection(
            result.Diagnostics,
            diagnostic => Assert.Contains("contrôle", diagnostic.Message),
            diagnostic => Assert.Contains("Surrogate", diagnostic.Message));
    }

    [Theory]
    [InlineData(@"{\rtf1 \B a\PLAIN b}", "<p><strong>a</strong>b</p>")]
    [InlineData(@"{\rtf1 \I a\I0 b\Ul c\ULNONE d}", "<p><em>a</em>b<u>c</u>d</p>")]
    public void StyleControlWordsIgnoreCaseLikeOtherControlWords(string rtf, string expected)
    {
        var result = RtfHtmlConverter.Convert(rtf);

        Assert.Equal(expected, result.Html);
        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public void StreamLengthFailureThrowsTypedIoException()
    {
        var exception = Assert.Throws<RtfIoException>(() => RtfHtmlConverter.Convert(new FailingLengthStream()));

        Assert.IsType<IOException>(exception.InnerException);
    }

    private sealed class FailingLengthStream : MemoryStream
    {
        public override long Length => throw new IOException("panne");
    }

    [Fact]
    public void IgnoresRawNullAfterTheDocument()
    {
        var result = RtfHtmlConverter.Convert("{\\rtf1 a\\par}\r\n\0");

        Assert.Equal("<p>a</p>", result.Html);
        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public void ConvertsTextReaderAndStreamInputsWithoutClosingThem()
    {
        const string rtf = @"{\rtf1\ansi\b Caf\'e9}";
        using var reader = new StringReader(rtf);
        using var stream = new MemoryStream(Encoding.ASCII.GetBytes(rtf));

        Assert.Equal("<p><strong>Café</strong></p>", RtfHtmlConverter.Convert(reader).Html);
        Assert.Equal("<p><strong>Café</strong></p>", RtfHtmlConverter.Convert(stream).Html);
        Assert.Equal(-1, reader.Peek());
        Assert.True(stream.CanRead);
    }

    [Theory]
    [InlineData(@"{\rtf1\uc1\u-10179?\u-8704?}")]
    [InlineData(@"{\rtf1\uc1\u-10179\'3f\u-8704\'3f}")]
    [InlineData(@"{\rtf1\uc2\u-10179??\u-8704??}")]
    [InlineData("{\\rtf1\\uc1\\u-10179?\r\n\\u-8704?}")]
    public void SurrogatePairWithFallbackBetweenHalvesYieldsEmoji(string rtf)
    {
        var result = RtfHtmlConverter.Convert(rtf);

        Assert.Equal("<p>\U0001F600</p>", result.Html);
        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public void TextBeyondTheFallbackStillBreaksASurrogatePair()
    {
        var result = RtfHtmlConverter.Convert(@"{\rtf1\uc1\u-10179?x\u-8704?}");

        Assert.Equal("<p>\uFFFDx\uFFFD</p>", result.Html);
        Assert.Equal(2, result.Diagnostics.Count);
    }

    [Fact]
    public void Windows1252DoubleQuotesKeepTheirDirection()
    {
        const string expected = "<p>\u201Ca\u201D</p>";

        Assert.Equal(expected, Html(@"{\rtf1\ansi\'93a\'94}"));
        using var stream = new MemoryStream([.. Encoding.ASCII.GetBytes(@"{\rtf1\ansi "), 0x93, (byte)'a', 0x94, (byte)'}']);
        Assert.Equal(expected, RtfHtmlConverter.Convert(stream).Html);
    }
}
