using System.Text;
using Coldwire.Rtf2Html.Internal;
using Xunit;
namespace Coldwire.Rtf2Html.Internal;

public sealed class RtfParserTests
{
    [Fact]
    public void RtfParser_PreservesAsciiText()
    {
        var document = RtfParser.Parse(new RtfSource(@"{\rtf1\ansi Bonjour}"));

        Assert.Equal("Bonjour", document.VisibleText);
    }

    [Fact]
    public void RtfParser_PreservesHexCodePageText()
    {
        var document = RtfParser.Parse(new RtfSource(@"{\rtf1\ansi\ansicpg1252 caf\'e9}"));

        Assert.Equal("café", document.VisibleText);
    }

    [Fact]
    public void RtfParser_PreservesUnicodeAndSkipsFallback()
    {
        var document = RtfParser.Parse(new RtfSource(@"{\rtf1\ansi\uc1\u945?}"));

        Assert.Equal("α", document.VisibleText);
    }

    [Fact]
    public void RtfParser_IgnoresFontTableAndKeepsFollowingText()
    {
        var document = RtfParser.Parse(new RtfSource(@"{\rtf1\ansi{\fonttbl{\f0 Arial;}}Texte}"));

        Assert.Equal("Texte", document.VisibleText);
    }

    [Fact]
    public void RtfParser_IgnoresUnknownBinaryGroupAndKeepsFollowingText()
    {
        var document = RtfParser.Parse(new RtfSource(@"{\rtf1\ansi{\*\unknown\bin8 ABCDEFGH}Fin}"));

        Assert.Equal("Fin", document.VisibleText);
        Assert.Contains(document.Diagnostics, diagnostic => diagnostic.CodeText == "BINARY-IGNORED");
    }

    [Fact]
    public void RtfParser_RecoversUnbalancedGroup()
    {
        var document = RtfParser.Parse(new RtfSource(@"{\rtf1\ansi Bonjour"));

        Assert.Equal("Bonjour", document.VisibleText);
        Assert.Contains(document.Diagnostics, diagnostic => diagnostic.CodeText == "UNBALANCED-GROUP");
    }

    [Fact]
    public void RtfParser_ParsesTextFromStream()
    {
        var bytes = Encoding.UTF8.GetBytes(@"{\rtf1\ansi Texte}");
        using var stream = new MemoryStream(bytes);

        var document = RtfParser.Parse(new RtfSource(stream));

        Assert.Equal("Texte", document.VisibleText);
        Assert.True(stream.CanRead);
    }

    [Fact]
    public void RtfParser_AppliesCodePageToStream()
    {
        var prefix = Encoding.UTF8.GetBytes(@"{\rtf1\ansi\ansicpg1252 caf");
        var suffix = Encoding.UTF8.GetBytes("}");
        var bytes = prefix.Concat(new byte[] { 0xe9 }).Concat(suffix).ToArray();
        using var stream = new MemoryStream(bytes);

        var document = RtfParser.Parse(new RtfSource(stream));

        Assert.Equal("café", document.VisibleText);
    }

    [Fact]
    public void RtfParser_IgnoresUnicodeSurrogateValue()
    {
        var document = RtfParser.Parse(new RtfSource(@"{\rtf1\ansi\u55296?}"));

        Assert.Equal(string.Empty, document.VisibleText);
    }
}
