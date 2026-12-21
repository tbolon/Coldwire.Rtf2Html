using System.Text;
using Xunit;

namespace Coldwire.Rtf2Html;

public sealed class FontEncodingTests
{
    /// <summary>Écrit des octets donnés en hexadécimal sous la forme des apostrophes RTF.</summary>
    private static string Escape(string hex)
    {
        var builder = new StringBuilder();
        for (var index = 0; index < hex.Length; index += 2)
        {
            builder.Append('\\').Append('\'').Append(hex, index, 2);
        }

        return builder.ToString();
    }

    private static RtfConversionResult Convert(string fontProperties, string body) =>
        RtfConverter.ToHtml(@"{\rtf1\ansi\ansicpg1252\deff0{\fonttbl{\f0\fnil\fcharset0 A;}{\f1\fnil" +
            fontProperties + @" B;}}" + body + "}");

    [Theory]
    [InlineData(238, "b99c", "ąś")]
    [InlineData(204, "cff0e8", "При")]
    [InlineData(161, "e1e2", "αβ")]
    [InlineData(162, "f0fd", "ğı")]
    [InlineData(177, "e0e1", "אב")]
    [InlineData(178, "c7c8", "اب")]
    [InlineData(186, "e0eb", "ąė")]
    [InlineData(163, "d0f5", "Đơ")]
    [InlineData(222, "a1a2", "กข")]
    [InlineData(128, "82a082a2", "あい")]
    [InlineData(134, "d6d0cec4", "中文")]
    [InlineData(129, "c7d1", "한")]
    [InlineData(136, "a4a4", "中")]
    [InlineData(77, "8e", "é")]
    [InlineData(254, "82", "é")]
    [InlineData(2, "b7", "·")]
    public void FontCharsetIsDecoded(int charset, string bytes, string expected)
    {
        var result = Convert(@"\fcharset" + charset, @"\f1 " + Escape(bytes) + @"\f0 " + Escape("e9"));

        Assert.Equal("<p>" + expected + "é</p>", result.Html);
        Assert.Empty(result.Diagnostics);
    }

    [Theory]
    [InlineData(1250, "b9", "ą")]
    [InlineData(1251, "ef", "п")]
    [InlineData(932, "82a0", "あ")]
    [InlineData(437, "82", "é")]
    public void DocumentCodePageIsDecoded(int codePage, string bytes, string expected)
    {
        var result = RtfConverter.ToHtml(@"{\rtf1\ansi\ansicpg" + codePage + " " + Escape(bytes) + "}");

        Assert.Equal("<p>" + expected + "</p>", result.Html);
        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public void FontCodePageTakesPrecedenceAndDoesNotChangeTheDocument()
    {
        var result = Convert(@"\fcharset0\cpg1251", @"\f1 " + Escape("ef") + @"\f0 " + Escape("ef"));

        Assert.Equal("<p>пï</p>", result.Html);
        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public void FontFollowsGroupsPlainAndDefaultFont()
    {
        var body = @"{\f1 " + Escape("ef") + "}" + Escape("ef") + @"\f1 " + Escape("ef") + @"\plain " + Escape("ef");

        Assert.Equal("<p>пïпï</p>", Convert(@"\fcharset204", body).Html);
        Assert.Equal("<p>п</p>", RtfConverter.ToHtml(@"{\rtf1\ansi\deff1{\fonttbl\f1\fcharset204 B;}" + Escape("ef") + "}").Html);
    }

    [Theory]
    [InlineData("83", @"\\", "ソ")]
    [InlineData("83", @"\{", "ボ")]
    [InlineData("82", "r", "Ｓ")]
    public void SecondByteOfAsianCharacterMayBeWrittenAsAscii(string lead, string trail, string expected)
    {
        var html = Convert(@"\fcharset128", @"{\f1 " + Escape(lead) + trail + "}").Html;

        Assert.Contains(expected, html, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(255)]
    [InlineData(181)]
    public void UndecodedCharsetKeepsTextAndIsDiagnosed(int charset)
    {
        var result = Convert(@"\fcharset" + charset, @"\f1 a" + Escape("e9") + "b");

        Assert.Equal("<p>aéb</p>", result.Html);
        Assert.Equal(RtfDiagnosticCode.UnknownCodePage, Assert.Single(result.Diagnostics).Code);
    }

    [Fact]
    public void UndefinedByteDoesNotRemoveItsNeighbours()
    {
        var result = RtfConverter.ToHtml(@"{\rtf1 " + Escape("418142") + "}");

        Assert.Equal("<p>A\uFFFDB</p>", result.Html);
        Assert.Equal(RtfDiagnosticCode.TextDegradation, Assert.Single(result.Diagnostics).Code);
    }

    [Fact]
    public void UnicodeCharactersIgnoreTheFontCharset()
    {
        var result = Convert(@"\fcharset204", @"\f1\uc1\u261" + Escape("b9") + "x");

        Assert.Equal("<p>ąx</p>", result.Html);
        Assert.Empty(result.Diagnostics);
    }
}
