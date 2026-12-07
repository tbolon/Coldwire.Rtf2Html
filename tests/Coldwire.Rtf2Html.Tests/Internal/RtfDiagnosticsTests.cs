using System.Text;
using Xunit;

namespace Coldwire.Rtf2Html.Internal;

public sealed class RtfDiagnosticsTests
{
    [Fact]
    public void RtfParser_TruncatedBinaryRemainsGlobalError()
    {
        var source = new RtfSource(
            new MemoryStream(Encoding.ASCII.GetBytes(@"{\rtf1\ansi\bin8 abc}")));

        Assert.Throws<RtfParseException>(() => RtfParser.Parse(source));
    }

    [Fact]
    public void RtfParser_StreamDiagnosticsRemainInSourceOrder()
    {
        var prefix = Encoding.ASCII.GetBytes(@"{\rtf1\ansi\ansicpg65001 ");
        var malformed = new byte[] { 0xe2, 0x28, 0xa1 };
        var suffix = Encoding.ASCII.GetBytes("}");
        var bytes = prefix.Concat(malformed).Concat(suffix).ToArray();
        using var stream = new MemoryStream(bytes);

        var document = RtfParser.Parse(new RtfSource(stream));
        var streamDiagnostics = document.Diagnostics
            .Where(diagnostic => diagnostic.Construction ==
                RtfDiagnosticConstruction.Stream)
            .ToArray();

        Assert.True(streamDiagnostics.Length >= 1);
        Assert.True(Enumerable.Range(0, streamDiagnostics.Length - 1)
            .All(index => streamDiagnostics[index].SourceOffset
                <= streamDiagnostics[index + 1].SourceOffset));
    }

    [Fact]
    public void RtfDiagnostic_ExposesSeverityCodeAndConstruction()
    {
        var diagnostic = new RtfDiagnostic(
            RtfDiagnosticSeverity.Warning,
            RtfDiagnosticCode.UnsupportedConstruction,
            "Construction ignorée.",
            "Le groupe associé est ignoré.",
            RtfDiagnosticConstruction.Group,
            42);

        Assert.Equal(RtfDiagnosticSeverity.Warning, diagnostic.Severity);
        Assert.Equal(RtfDiagnosticCode.UnsupportedConstruction, diagnostic.Code);
        Assert.Equal(RtfDiagnosticConstruction.Group, diagnostic.Construction);
        Assert.Equal(42, diagnostic.SourceOffset);
    }
}
