using Xunit;

namespace Coldwire.Rtf2Html.Internal;

public sealed class RtfParserArchitectureTests
{
    [Fact]
    public void RtfParserContext_StrictCodeThrowsImmediately()
    {
        var strictCodes = new HashSet<RtfDiagnosticCode>
        {
            RtfDiagnosticCode.TextDegradation,
        };
        var context = new RtfParserContext(new RtfSource("{\\rtf1}"), strictCodes);

        Assert.Throws<RtfStrictModeException>(() =>
            context.AddDiagnostic(
                RtfDiagnosticSeverity.Error,
                RtfDiagnosticCode.TextDegradation,
                "test",
                "test",
                RtfDiagnosticConstruction.Text,
                0));
    }

    [Fact]
    public void RtfParserContext_UnselectedStrictCodeKeepsContext()
    {
        var strictCodes = new HashSet<RtfDiagnosticCode>
        {
            RtfDiagnosticCode.UnknownCodePage,
        };
        var context = new RtfParserContext(new RtfSource("{\\rtf1}"), strictCodes);

        var diagnostic = context.AddDiagnostic(
            RtfDiagnosticSeverity.Error,
            RtfDiagnosticCode.TextDegradation,
            "test",
            "test",
            RtfDiagnosticConstruction.Text,
            0);

        Assert.Single(context.Diagnostics);
        Assert.Same(diagnostic, context.Diagnostics[0]);
    }

    [Fact]
    public void RtfScopeFrame_InheritsIgnoredState()
    {
        var context = new RtfParserContext(
            new RtfSource("{\\rtf1}"),
            new HashSet<RtfDiagnosticCode>());
        context.Scopes.Peek().IsIgnored = true;

        context.PushScope();

        Assert.True(context.IsCurrentScopeIgnored);
    }
}
