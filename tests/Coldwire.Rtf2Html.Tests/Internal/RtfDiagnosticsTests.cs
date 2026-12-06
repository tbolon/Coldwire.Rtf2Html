using Xunit;

namespace Coldwire.Rtf2Html.Internal;

public sealed class RtfDiagnosticsTests
{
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
