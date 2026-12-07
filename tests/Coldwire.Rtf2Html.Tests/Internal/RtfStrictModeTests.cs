using Xunit;
using System.Text;

namespace Coldwire.Rtf2Html.Internal;

public sealed class RtfStrictModeTests
{
    [Fact]
    public void RtfParser_StrictTextDegradationThrowsForSurrogate()
    {
        var strictCodes = new HashSet<RtfDiagnosticCode>
        {
            RtfDiagnosticCode.TextDegradation,
        };

        Assert.Throws<RtfStrictModeException>(() =>
            RtfParser.Parse(
                new RtfSource(@"{\rtf1\ansi\u55296?}"),
                strictCodes));
    }

    [Fact]
    public void RtfParser_NonSelectedStrictCodeKeepsUnbalancedGroupRecovery()
    {
        var strictCodes = new HashSet<RtfDiagnosticCode>
        {
            RtfDiagnosticCode.UnknownCodePage,
        };

        var document = RtfParser.Parse(
            new RtfSource(@"{\rtf1\ansi Bonjour"),
            strictCodes);

        Assert.Equal("Bonjour", document.VisibleText);
    }

    [Fact]
    public void RtfParser_StrictUnbalancedGroupThrowsOnce()
    {
        var strictCodes = new HashSet<RtfDiagnosticCode>
        {
            RtfDiagnosticCode.UnbalancedGroup,
        };

        var exception = Assert.Throws<RtfStrictModeException>(() =>
            RtfParser.Parse(
                new RtfSource(@"{\rtf1\ansi Bonjour"),
                strictCodes));

        Assert.Equal(RtfDiagnosticCode.UnbalancedGroup, exception.Diagnostic.Code);
    }

    [Fact]
    public void RtfParser_StrictTextDegradationThrows()
    {
        var strictCodes = new HashSet<RtfDiagnosticCode>
        {
            RtfDiagnosticCode.TextDegradation,
        };

        Assert.Throws<RtfStrictModeException>(
            () => RtfParser.Parse(
                new RtfSource(@"{\rtf1\ansi\u55296?}"),
                strictCodes));
    }

    [Fact]
    public void RtfParser_NonSelectedStrictCodeKeepsRecovery()
    {
        var strictCodes = new HashSet<RtfDiagnosticCode>
        {
            RtfDiagnosticCode.UnknownCodePage,
        };

        var document = RtfParser.Parse(
            new RtfSource(@"{\rtf1\ansi Bonjour"),
            strictCodes);

        Assert.Equal("Bonjour", document.VisibleText);
    }

    [Fact]
    public void RtfParser_StrictStreamDegradationFailsDuringReadingBeforeLaterText()
    {
        var prefix = Encoding.ASCII.GetBytes(@"{\rtf1\ansi\ansicpg65001 ");
        var malformed = new byte[] { 0xe2, 0x28, 0xa1 };
        var suffix = Encoding.ASCII.GetBytes(" LaterText}");
        using var stream = new MemoryStream(prefix.Concat(malformed).Concat(suffix).ToArray());
        var strictCodes = new HashSet<RtfDiagnosticCode>
        {
            RtfDiagnosticCode.TextDegradation,
        };

        var exception = Assert.Throws<RtfStrictModeException>(
            () => RtfParser.Parse(new RtfSource(stream), strictCodes));

        Assert.Equal(RtfDiagnosticConstruction.Stream, exception.Diagnostic.Construction);
    }
}
