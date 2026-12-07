using Xunit;

namespace Coldwire.Rtf2Html.Internal;

public sealed class RtfParserArchitectureTests
{
    [Fact]
    public void RtfTokenHandlerRegistry_ResolvesExactControlBeforeFallback()
    {
        var registry = new RtfTokenHandlerRegistry();
        var exact = new RtfTestHandler();
        var fallback = new RtfTestHandler();
        registry.RegisterControlWord("unknown", exact);
        registry.RegisterTokenKind(RtfTokenKind.ControlWord, fallback);

        var resolved = registry.Resolve(
            new RtfControlWordToken("unknown", null, 0));

        Assert.Same(exact, resolved);
    }

    [Fact]
    public void RtfTokenHandlerRegistry_ResolvesUnknownControlToFallback()
    {
        var registry = new RtfTokenHandlerRegistry();
        var fallback = new RtfTestHandler();
        registry.RegisterTokenKind(RtfTokenKind.ControlWord, fallback);

        var resolved = registry.Resolve(
            new RtfControlWordToken("other", null, 0));

        Assert.Same(fallback, resolved);
    }

    [Fact]
    public void RtfTokenHandlerRegistry_ResolvesGroupKinds()
    {
        var registry = new RtfTokenHandlerRegistry();
        var start = new RtfTestHandler();
        var end = new RtfTestHandler();
        registry.RegisterTokenKind(RtfTokenKind.GroupStart, start);
        registry.RegisterTokenKind(RtfTokenKind.GroupEnd, end);

        Assert.Same(start, registry.Resolve(new RtfGroupStartToken(0)));
        Assert.Same(end, registry.Resolve(new RtfGroupEndToken(1)));
    }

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

    [Fact]
    public void RtfDocumentAndContextDoNotExposeAstStructures()
    {
        Assert.DoesNotContain(
            typeof(RtfDocument).GetProperties(),
            property => property.Name is "RootGroups");

        Assert.DoesNotContain(
            typeof(RtfParserContext).Assembly.GetTypes(),
            type => type.Name == "RtfGroup");

        var context = new RtfParserContext(
            new RtfSource(@"{\rtf1\ansi Bonjour}"),
            new HashSet<RtfDiagnosticCode>());
        context.FinalizeDocument();

        var first = context.Document;
        Assert.Same(first, context.Document);
    }

    private sealed class RtfTestHandler : IRtfTokenHandler
    {
        public void Handle(RtfParserContext context, RtfToken token)
        {
        }
    }
}
