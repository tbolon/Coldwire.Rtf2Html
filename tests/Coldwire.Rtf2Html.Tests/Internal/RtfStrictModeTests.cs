using Xunit;

namespace Coldwire.Rtf2Html.Internal;

public sealed class RtfStrictModeTests
{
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
}
