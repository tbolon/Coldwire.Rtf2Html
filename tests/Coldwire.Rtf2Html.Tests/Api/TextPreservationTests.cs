using System.Text.RegularExpressions;
using Xunit;

namespace Coldwire.Rtf2Html;

public sealed class TextPreservationTests
{
    /// <summary>Mises en forme courantes, prises en charge ou non, et control words inconnus.</summary>
    private static readonly string[] Formats =
    [
        @"\b", @"\b0", @"\i", @"\ul", @"\uld", @"\uldb", @"\ulnone", @"\strike", @"\striked1", @"\super", @"\sub",
        @"\nosupersub", @"\caps", @"\scaps", @"\outl", @"\shad", @"\v", @"\fs48", @"\f1", @"\f99", @"\cf1",
        @"\highlight2", @"\cb3", @"\plain", @"\pard", @"\qc", @"\qj", @"\qr", @"\li720", @"\ri720", @"\fi-360",
        @"\sa200", @"\sl276\slmult1", @"\rtlch", @"\rtlpar", @"\lang1036", @"\kerning2", @"\expndtw10", @"\tx720",
        @"\outlinelevel0", @"\s1", @"\cs10", @"\keep", @"\keepn", @"\intbl", @"\trowd\cellx1000", @"\sectd",
        @"\inconnu", @"\inconnu42", @"\inconnu-7", @"\unknown", @"\li99999999999", @"\bin12",
    ];

    public static TheoryData<string> AllFormats()
    {
        var data = new TheoryData<string>();
        foreach (var format in Formats)
        {
            data.Add(format);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(AllFormats))]
    public void FormattingNeverRemovesText(string format)
    {
        var rtf = @"{\rtf1\ansi{\fonttbl{\f0 A;}{\f1\fcharset0 B;}}avant " + format + " un{" + format + " deux{" + format +
            " trois}}" + format + " quatre}";

        AssertConversion("avant undeuxtroisquatre\n", rtf);
    }

    [Theory]
    [InlineData(@"\trowd\cellx1000\cellx2000 un\cell deux\cell\row trois\cell quatre\cell\row", "un    deux    \ntrois    quatre    \n\n")]
    [InlineData(@"un\nestcell deux\nestrow trois", "un    deux\ntrois\n")]
    [InlineData(@"{\*\nesttableprops\trowd\nestrow}{\nonesttables\par}fin", "\n\nfin\n")]
    [InlineData(@"un\column deux\softline trois\line quatre\sect cinq\page six", "un\ndeux\ntrois\nquatre\ncinq\nsix\n")]
    [InlineData(@"{\pntext\f1\'b7\tab}{\*\pn\pnlvlblt\pnf1{\pntxtb\'b7}}un\par{\pntext 2.\tab}deux\par", "·    un\n2.    deux\n")]
    [InlineData(@"{\field{\*\fldinst{HYPERLINK ""http://example.org""}}{\fldrslt{\ul lien}}} fin", "lien fin\n")]
    [InlineData(@"a{\pict\pngblip 89504e47}b{\*\shppict{\pict 00}}c", "abc\n")]
    [InlineData(@"a{\object\objemb{\*\objdata 0102}{\result objet}}b", "aobjetb\n")]
    [InlineData(@"caf\'e9 \u8364? \u-10179?\u-8704? \{x\} \\ a\~b", "café € 😀 {x} \\ a b\n")]
    [InlineData(@"a\zwj b\zwnj c\ltrmark d\rtlmark e", "a\u200Db\u200Cc\u200Ed\u200Fe\n")]
    [InlineData(@"a   b\tab c", "a   b    c\n")]
    [InlineData(@"  debut\par   suite\line   fin", "  debut\n  suite\n  fin\n")]
    [InlineData(@"un\:deux\|trois", "undeuxtrois\n")]
    [InlineData(@"a}b", "ab\n")]
    [InlineData(@"{{{a", "a\n")]
    [InlineData(@"<script>&amp;</script>", "<script>&amp;</script>\n")]
    public void StructuredContentKeepsItsText(string body, string expected)
    {
        AssertConversion(expected, @"{\rtf1\ansi " + body + "}");
    }

    [Fact]
    public void SpacesAndTabsStayVisible()
    {
        Assert.Equal(
            "<p>a \u00A0\u00A0b\u00A0\u00A0\u00A0\u00A0 c</p><p>\u00A0d</p>",
            RtfConverter.ToHtml(@"{\rtf1 a   b\tab  c\par  d}").Html);
    }

    [Fact]
    public void TruncatedDocumentsNeverThrowAnythingElse()
    {
        const string rtf = @"{\rtf1\ansi\ansicpg932{\fonttbl{\f0\fcharset128 A;}}\f0 \'82\'a0\u233?\b x{\pict 00}\bin3 abc\par}";

        for (var length = 0; length <= rtf.Length; length++)
        {
            var exception = Record.Exception(() => RtfConverter.ToHtml(rtf.Substring(0, length)));
            Assert.True(exception is null or RtfConversionException, length + " : " + exception);
        }
    }

    private static void AssertConversion(string expected, string rtf)
    {
        var html = RtfConverter.ToHtml(rtf).Html;

        Assert.Equal(expected, HtmlText.Extract(html));
        Assert.All(
            Regex.Matches(html, "<[^>]*>").Cast<Match>().Select(match => match.Value),
            tag => Assert.Matches("^(</?(p|strong|em|u)>|<br />)$", tag));
    }
}
