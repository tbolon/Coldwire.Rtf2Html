using System.Text;
using Coldwire.Rtf2Html.Internal;
using Xunit;
namespace Coldwire.Rtf2Html.Internal;

public sealed class RtfParserTests
{
    [Fact]
    public void RtfParser_Windows1252DecodesEuroPositionByte()
    {
        var document = RtfParser.Parse(
            new RtfSource(@"{\rtf1\ansi\ansicpg1252\'80}"));

        Assert.Equal("€", document.VisibleText);
    }

    [Fact]
    public void RtfParser_Windows1252DecodesSmartQuote()
    {
        var document = RtfParser.Parse(
            new RtfSource(@"{\rtf1\ansi\ansicpg1252\'93}"));

        Assert.Equal("\u201D", document.VisibleText);
    }

    [Fact]
    public void RtfParser_StreamChangeToUtf8AcrossReadBlocks()
    {
        var bytes = Encoding.ASCII.GetBytes(@"{\rtf1\ansi\ansicpg65001 ");
        var euro = new byte[] { 0xe2, 0x82, 0xac };
        using var stream = new MemoryStream(
            bytes.Concat(euro).Concat(Encoding.ASCII.GetBytes("}")).ToArray());

        var document = RtfParser.Parse(new RtfSource(stream));

        Assert.Equal("€", document.VisibleText);
    }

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
        Assert.Contains(document.Diagnostics, diagnostic =>
            diagnostic.Code == RtfDiagnosticCode.UnsupportedConstruction &&
            diagnostic.Severity == RtfDiagnosticSeverity.Warning &&
            diagnostic.Construction == RtfDiagnosticConstruction.Binary);
    }

    [Fact]
    public void RtfParser_RecoversUnbalancedGroup()
    {
        var document = RtfParser.Parse(new RtfSource(@"{\rtf1\ansi Bonjour"));

        Assert.Equal("Bonjour", document.VisibleText);
        Assert.Contains(document.Diagnostics, diagnostic =>
            diagnostic.Code == RtfDiagnosticCode.UnbalancedGroup &&
            diagnostic.Severity == RtfDiagnosticSeverity.Error &&
            diagnostic.Construction == RtfDiagnosticConstruction.Group);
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
    public void RtfParser_UnicodeHighSurrogateUsesReplacement()
    {
        var document = RtfParser.Parse(new RtfSource(@"{\rtf1\ansi\u55296?}"));

        Assert.Equal("\uFFFD", document.VisibleText);
    }

    [Fact]
    public void RtfParser_UnknownControlUsesUnsupportedConstruction()
    {
        var document = RtfParser.Parse(new RtfSource(@"{\rtf1\ansi{\*\unknown}Fin}"));

        Assert.Contains(document.Diagnostics, diagnostic =>
            diagnostic.Code == RtfDiagnosticCode.UnsupportedConstruction &&
            diagnostic.Severity == RtfDiagnosticSeverity.Warning &&
            diagnostic.Construction == RtfDiagnosticConstruction.ControlWord);
        Assert.Equal("Fin", document.VisibleText);
    }

    [Fact]
    public void RtfParser_UnknownCodePageUsesUnknownCodePage()
    {
        var bytes = System.Text.Encoding.ASCII.GetBytes(@"{\rtf1\ansi\ansicpg9999 caf\'e9}");
        using var stream = new MemoryStream(bytes);
        var document = RtfParser.Parse(new RtfSource(stream));

        Assert.Contains(document.Diagnostics, diagnostic =>
            diagnostic.Code == RtfDiagnosticCode.UnknownCodePage &&
            diagnostic.Severity == RtfDiagnosticSeverity.Warning &&
            diagnostic.Construction == RtfDiagnosticConstruction.CodePage);
    }

    [Fact]
    public void RtfParser_UnbalancedGroupUsesErrorAndKeepsText()
    {
        var document = RtfParser.Parse(new RtfSource(@"{\rtf1\ansi Bonjour"));

        Assert.Equal("Bonjour", document.VisibleText);
        Assert.Contains(document.Diagnostics, diagnostic =>
            diagnostic.Code == RtfDiagnosticCode.UnbalancedGroup &&
            diagnostic.Severity == RtfDiagnosticSeverity.Error &&
            diagnostic.Construction == RtfDiagnosticConstruction.Group);
    }

    [Fact]
    public void RtfParser_InvalidHexEscapeUsesTextDegradation()
    {
        var document = RtfParser.Parse(new RtfSource(@"{\rtf1\ansi\'GG}"));

        Assert.Contains(document.Diagnostics, diagnostic =>
            diagnostic.Code == RtfDiagnosticCode.TextDegradation &&
            diagnostic.Severity == RtfDiagnosticSeverity.Error &&
            diagnostic.Construction == RtfDiagnosticConstruction.ControlSymbol);
    }

    [Fact]
    public void RtfParser_NegativeBinaryLengthUsesTextDegradation()
    {
        var document = RtfParser.Parse(new RtfSource(@"{\rtf1\ansi\bin-1 abc}"));

        Assert.Contains(document.Diagnostics, diagnostic =>
            diagnostic.Code == RtfDiagnosticCode.TextDegradation &&
            diagnostic.Severity == RtfDiagnosticSeverity.Error &&
            diagnostic.Construction == RtfDiagnosticConstruction.Binary);
    }

    [Fact]
    public void RtfParser_IsolatedTextSurrogateUsesTextDegradation()
    {
        var source = "{\\rtf1\\ansi " + '\uD800' + "Fin}";
        var document = RtfParser.Parse(new RtfSource(source));

        Assert.Equal("\uFFFDFin", document.VisibleText);
        Assert.Contains(document.Diagnostics, diagnostic =>
            diagnostic.Code == RtfDiagnosticCode.TextDegradation &&
            diagnostic.Construction == RtfDiagnosticConstruction.Text);
    }

    [Fact]
    public void RtfParser_IncompleteUtf8AtEofUsesTextDegradation()
    {
        var bytes = Encoding.ASCII.GetBytes(@"{\rtf1\ansi\ansicpg65001 caf");
        var incomplete = bytes
            .Concat(new byte[] { 0xe2, 0x82 })
            .Concat(Encoding.ASCII.GetBytes("}"))
            .ToArray();
        using var stream = new MemoryStream(incomplete);

        var document = RtfParser.Parse(new RtfSource(stream));

        Assert.Equal("caf\uFFFD", document.VisibleText);
        Assert.Contains(document.Diagnostics, diagnostic =>
            diagnostic.Code == RtfDiagnosticCode.TextDegradation &&
            diagnostic.Construction == RtfDiagnosticConstruction.Stream);
    }

    [Fact]
    public void RtfParser_UnknownCodePageOnTextReaderUsesUnknownCodePage()
    {
        using var reader = new StringReader(@"{\rtf1\ansi\ansicpg9999 caf}");
        var document = RtfParser.Parse(new RtfSource(reader));

        Assert.Contains(document.Diagnostics, diagnostic =>
            diagnostic.Code == RtfDiagnosticCode.UnknownCodePage &&
            diagnostic.Severity == RtfDiagnosticSeverity.Warning &&
            diagnostic.Construction == RtfDiagnosticConstruction.CodePage);
        Assert.Equal("caf", document.VisibleText);
    }

    [Fact]
    public void RtfParser_SupportedCodePageOnTextReaderDoesNotAddUnknownCodePage()
    {
        using var reader = new StringReader(@"{\rtf1\ansi\ansicpg65001 caf}");
        var document = RtfParser.Parse(new RtfSource(reader));

        Assert.Equal("caf", document.VisibleText);
        Assert.DoesNotContain(document.Diagnostics, diagnostic =>
            diagnostic.Code == RtfDiagnosticCode.UnknownCodePage);
    }

    [Fact]
    public void RtfParser_HexUtf8SequenceProducesCharacter()
    {
        var document = RtfParser.Parse(new RtfSource(@"{\rtf1\ansi\ansicpg65001\'e2\'82\'ac}"));

        Assert.Equal("€", document.VisibleText);
    }

    [Fact]
    public void RtfParser_StrictTextDegradationThrowsAtIncompleteUtf8Eof()
    {
        var bytes = Encoding.ASCII.GetBytes(@"{\rtf1\ansi\ansicpg65001 caf");
        var incomplete = bytes.Concat(new byte[] { 0xe2, 0x82 }).Concat(Encoding.ASCII.GetBytes("}")).ToArray();
        using var stream = new MemoryStream(incomplete);
        var strictCodes = new HashSet<RtfDiagnosticCode>
        {
            RtfDiagnosticCode.TextDegradation,
        };

        Assert.Throws<RtfStrictModeException>(
            () => RtfParser.Parse(new RtfSource(stream), strictCodes));
    }

    [Fact]
    public void RtfParser_ValidUtf16HighLowPairCombinesToCodePoint()
    {
        var document = RtfParser.Parse(new RtfSource(@"{\rtf1\ansi\uc1\u55357\u56832?}"));

        Assert.Equal("\uD83D\uDE00", document.VisibleText);
        Assert.DoesNotContain(document.Diagnostics, diagnostic =>
            diagnostic.Code == RtfDiagnosticCode.TextDegradation &&
            diagnostic.Construction == RtfDiagnosticConstruction.Unicode);
    }

    [Fact]
    public void RtfParser_SignedUtf16HighLowPairCombinesToCodePoint()
    {
        var document = RtfParser.Parse(new RtfSource(@"{\rtf1\ansi\uc1\u-10179\u-8704?}"));

        Assert.Equal("\uD83D\uDE00", document.VisibleText);
        Assert.DoesNotContain(document.Diagnostics, diagnostic =>
            diagnostic.Code == RtfDiagnosticCode.TextDegradation &&
            diagnostic.Construction == RtfDiagnosticConstruction.Unicode);
    }

    [Fact]
    public void RtfParser_IsolatedAndInvalidUtf16SurrogatesDiagnoseOnce()
    {
        var document = RtfParser.Parse(new RtfSource(@"{\rtf1\ansi\uc1\u55296?\u55297?}"));

        Assert.False(document.VisibleText.Contains('\uD800'));
        Assert.False(document.VisibleText.Contains('\uDC00'));
        var degradation = document.Diagnostics.Where(diagnostic =>
            diagnostic.Code == RtfDiagnosticCode.TextDegradation);
        Assert.Equal(2, degradation.Count());
    }

    [Fact]
    public void RtfParser_LowSurrogateFollowedByTextUsesReplacementOnce()
    {
        var document = RtfParser.Parse(
            new RtfSource(@"{\rtf1\ansi\uc1\u-8960?Fin}"));

        Assert.Equal("\uFFFDFin", document.VisibleText);
        Assert.Equal(1, document.Diagnostics.Count(diagnostic =>
            diagnostic.Code == RtfDiagnosticCode.TextDegradation &&
            diagnostic.Construction == RtfDiagnosticConstruction.Unicode));
    }

    [Fact]
    public void RtfParser_HighSurrogateWithoutLowSurrogateIsReplacement()
    {
        var document = RtfParser.Parse(
            new RtfSource(@"{\rtf1\ansi\uc1\u55296?\u945?}"));

        Assert.Equal("\uFFFDα", document.VisibleText);
    }

    [Fact]
    public void RtfParser_UcFallbackRemovesOnlyDeclaredCharacters()
    {
        var document = RtfParser.Parse(
            new RtfSource(@"{\rtf1\ansi\uc2\u945ab}"));

        Assert.Equal("α", document.VisibleText);
    }

    [Fact]
    public void RtfParser_NestedUcFallbackCountDoesNotLeakToParent()
    {
        var document = RtfParser.Parse(
            new RtfSource(@"{\rtf1\ansi\uc1\u945?{\uc2\u946xy}\u947zQ}"));

        Assert.Equal("αβγQ", document.VisibleText);
    }

    [Fact]
    public void RtfParser_ValidUtf8ReplacementCharacterIsNotDiagnosedAsFallback()
    {
        var bytes = Encoding.ASCII.GetBytes(@"{\rtf1\ansi\ansicpg65001 ");
        var replacement = new byte[] { 0xef, 0xbf, 0xbd };
        var suffix = Encoding.ASCII.GetBytes("}");
        using var stream = new MemoryStream(bytes.Concat(replacement).Concat(suffix).ToArray());

        var document = RtfParser.Parse(new RtfSource(stream));

        Assert.Equal("\uFFFD", document.VisibleText);
        Assert.DoesNotContain(document.Diagnostics, diagnostic =>
            diagnostic.Code == RtfDiagnosticCode.TextDegradation &&
            diagnostic.Construction == RtfDiagnosticConstruction.Stream);
    }

    [Fact]
    public void RtfParser_MalformedUtf8ReplacementIsDiagnosed()
    {
        var bytes = Encoding.ASCII.GetBytes(@"{\rtf1\ansi\ansicpg65001 ");
        var malformed = new byte[] { 0xe2, 0x28, 0xa1 };
        var suffix = Encoding.ASCII.GetBytes("}");
        using var stream = new MemoryStream(bytes.Concat(malformed).Concat(suffix).ToArray());

        var document = RtfParser.Parse(new RtfSource(stream));

        Assert.True(document.VisibleText.Contains('\uFFFD'));
        Assert.Contains(document.Diagnostics, diagnostic =>
            diagnostic.Code == RtfDiagnosticCode.TextDegradation &&
            diagnostic.Construction == RtfDiagnosticConstruction.Stream);
    }

    [Fact]
    public void RtfParser_UnknownControlEmitsOneUnsupportedDiagnostic()
    {
        var document = RtfParser.Parse(new RtfSource(@"{\rtf1\ansi{\*\unknown}Fin}"));

        var unsupported = document.Diagnostics.Where(diagnostic =>
            diagnostic.Code == RtfDiagnosticCode.UnsupportedConstruction &&
            diagnostic.Construction == RtfDiagnosticConstruction.ControlWord);
        Assert.Single(unsupported);
        Assert.Equal("Fin", document.VisibleText);
    }

    [Fact]
    public void RtfParser_StreamDegradationDiagnosticsPreserveSourceOrder()
    {
        var first = Encoding.ASCII.GetBytes(@"{\rtf1\ansi\ansicpg65001 ");
        var firstMalformed = new byte[] { 0xe2, 0x82 };
        var middle = Encoding.ASCII.GetBytes(" between ");
        var secondMalformed = new byte[] { 0xe2, 0x28, 0xa1 };
        var suffix = Encoding.ASCII.GetBytes("}");
        using var stream = new MemoryStream(first.Concat(firstMalformed).Concat(middle).Concat(secondMalformed).Concat(suffix).ToArray());

        var document = RtfParser.Parse(new RtfSource(stream));
        var streamDiagnostics = document.Diagnostics.Where(diagnostic =>
            diagnostic.Construction == RtfDiagnosticConstruction.Stream).ToArray();

        Assert.True(streamDiagnostics.Length >= 1);
        Assert.True(streamDiagnostics.All(diagnostic => diagnostic.SourceOffset.HasValue));
        Assert.True(Enumerable.Range(0, streamDiagnostics.Length - 1).All(index =>
            streamDiagnostics[index].SourceOffset <= streamDiagnostics[index + 1].SourceOffset));
    }
}
