using System.Text;
using Xunit;

namespace Coldwire.Rtf2Html.Internal;

public sealed class RtfTextPreservationTests
{
    private static RtfDocument Parse(string rtf) => RtfParser.Parse(new RtfSource(rtf));

    [Theory]
    [InlineData(@"{\rtf1 a\{b\}c\\d}", @"a{b}c\d")]
    [InlineData(@"{\rtf1 a\~b\_c\-d}", "a\u00A0b\u2011c\u00ADd")]
    public void EscapedCharactersRemainVisible(string rtf, string expected)
    {
        Assert.Equal(expected, Parse(rtf).VisibleText);
    }

    [Theory]
    [InlineData(@"{\rtf1 a\par b}", "a\nb")]
    [InlineData(@"{\rtf1 a\line b}", "a\nb")]
    [InlineData(@"{\rtf1 a\tab b}", "a\tb")]
    [InlineData("{\\rtf1 a\\\r\nb}", "a\nb")]
    [InlineData("{\\rtf1 a\\\nb}", "a\nb")]
    [InlineData(@"{\rtf1 a\cell b\row c}", "a\tb\nc")]
    [InlineData(@"{\rtf1 a\sect b\page c}", "a\nb\nc")]
    [InlineData(@"{\rtf1 \lquote a\rquote\ldblquote b\rdblquote}", "\u2018a\u2019\u201Cb\u201D")]
    [InlineData(@"{\rtf1 \bullet\endash\emdash}", "\u2022\u2013\u2014")]
    [InlineData(@"{\rtf1 a\enspace b\emspace c\qmspace d}", "a\u2002b\u2003c\u2005d")]
    public void BreaksAndSpecialCharactersRemainVisibleWithoutDiagnostic(string rtf, string expected)
    {
        var document = Parse(rtf);

        Assert.Equal(expected, document.VisibleText);
        Assert.Empty(document.Diagnostics);
    }

    [Fact]
    public void RawLineEndingsAreNotText()
    {
        Assert.Equal("Bonjour", Parse("{\\rtf1\r\nBon\r\njour\r\n}").VisibleText);
    }

    [Fact]
    public void RawLineEndingDoesNotSplitMultibyteHexSequence()
    {
        var document = Parse("{\\rtf1\\ansicpg65001 \\'c3\r\n\\'a9}");

        Assert.Equal("é", document.VisibleText);
        Assert.Empty(document.Diagnostics);
    }

    [Theory]
    [InlineData(@"{\rtf1\uc1\u233\'e9 t}", "é t")]
    [InlineData("{\\rtf1\\uc1\\u233\r\n\\'e9t}", "ét")]
    [InlineData(@"{\rtf1\uc2\u8364\'80\'80x}", "€x")]
    [InlineData(@"{\rtf1\uc1\u233\{x}", "éx")]
    [InlineData(@"{\rtf1\uc1\u233\par x}", "éx")]
    public void UnicodeFallbackSkipsEscapesAndControlWords(string rtf, string expected)
    {
        Assert.Equal(expected, Parse(rtf).VisibleText);
    }

    [Theory]
    [InlineData(@"{\rtf1\uc1{\u233}abc}")]
    [InlineData(@"{\rtf1\uc1\u233{abc}}")]
    public void UnicodeFallbackStopsAtGroupBoundary(string rtf)
    {
        Assert.Equal("éabc", Parse(rtf).VisibleText);
    }

    [Theory]
    [InlineData(@"{\rtf1{\colortbl ;\red255\green0\blue0;}Texte}")]
    [InlineData(@"{\rtf1{\stylesheet{ Normal;}}Texte}")]
    [InlineData(@"{\rtf1{\info{\title Secret}{\author Moi}}Texte}")]
    public void MetadataDestinationsAreNotVisibleText(string rtf)
    {
        Assert.Equal("Texte", Parse(rtf).VisibleText);
    }

    [Theory]
    [InlineData(@"{\rtf1{\fonttbl{\f0\fnil\fcharset0 Calibri;}}Texte}")]
    [InlineData(@"{\rtf1{\colortbl ;\red255\green0\blue0;}Texte}")]
    [InlineData(@"{\rtf1{\stylesheet{\s0\snext0 Normal;}{\*\cs10\additive Police;}}Texte}")]
    [InlineData(@"{\rtf1{\info{\title Titre}{\creatim\yr2026\mo12}}Texte}")]
    public void MetadataTablesAreIgnoredWithoutDiagnosticEvenInStrictMode(string rtf)
    {
        var strictCodes = new HashSet<RtfDiagnosticCode>((RtfDiagnosticCode[])Enum.GetValues(typeof(RtfDiagnosticCode)));

        var document = RtfParser.Parse(new RtfSource(rtf), strictCodes);

        Assert.Equal("Texte", document.VisibleText);
        Assert.Empty(document.Diagnostics);
    }

    [Theory]
    [InlineData(@"{\rtf1{\colortbl;}\red255 Texte}", 1)]
    [InlineData(@"{\rtf1{\*\autre\red255 x;}Texte}", 2)]
    public void UnsupportedControlWordsOutsideMetadataTablesStayDiagnosed(string rtf, int expectedCount)
    {
        var document = Parse(rtf);

        Assert.Equal("Texte", document.VisibleText);
        Assert.Equal(expectedCount, document.Diagnostics.Count);
        Assert.All(document.Diagnostics, diagnostic => Assert.Equal(RtfDiagnosticCode.UnsupportedConstruction, diagnostic.Code));
    }

    [Fact]
    public void PictureDataIsOmittedWithDiagnostic()
    {
        var document = Parse(@"{\rtf1 a{\pict\pngblip 89504e47}b}");

        Assert.Equal("ab", document.VisibleText);
        Assert.Contains(document.Diagnostics, diagnostic =>
            diagnostic.Code == RtfDiagnosticCode.UnsupportedConstruction && diagnostic.Message.Contains("Image"));
    }

    [Theory]
    [InlineData(@"{\rtf1\uc-1 a}")]
    [InlineData(@"{\rtf1\uc33 a}")]
    public void OutOfRangeUnicodeFallbackCountIsDiagnosedAndIgnored(string rtf)
    {
        var document = Parse(rtf);

        Assert.Equal("a", document.VisibleText);
        Assert.Equal(RtfDiagnosticCode.TextDegradation, Assert.Single(document.Diagnostics).Code);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Bonjour")]
    public void SourceWithoutGroupThrowsParseException(string rtf)
    {
        Assert.Throws<RtfParseException>(() => Parse(rtf));
        Assert.Throws<RtfParseException>(() => RtfParser.Parse(new RtfSource(new MemoryStream(Encoding.ASCII.GetBytes(rtf)))));
    }

    [Fact]
    public void StreamReadFailureThrowsTypedIoException()
    {
        var exception = Assert.Throws<RtfIoException>(() => RtfParser.Parse(new RtfSource(new FailingStream())));

        Assert.IsType<IOException>(exception.InnerException);
    }

    [Fact]
    public void TypicalRichEditDocumentYieldsOnlyItsVisibleText()
    {
        var document = Parse(
            "{\\rtf1\\ansi\\ansicpg1252\\deff0{\\fonttbl{\\f0\\fnil\\fcharset0 Calibri;}}" +
            "{\\colortbl ;\\red255\\green0\\blue0;}\r\n{\\*\\generator Riched20 10.0}\\viewkind4\\uc1 \r\n" +
            "\\pard\\cf1\\f0\\fs22 Caf\\'e9 \\{ok\\}\\par\r\nFin\\par\r\n}\r\n");

        Assert.Equal("Café {ok}\nFin\n", document.VisibleText);
    }

    private sealed class FailingStream : MemoryStream
    {
        public override int Read(byte[] buffer, int offset, int count) => throw new IOException("panne");
    }
}
