using Xunit;

namespace Coldwire.Rtf2Html.Internal;

public sealed class HtmlDiagnosticsTests
{
    [Fact]
    public void HtmlFragmentResult_ExposesImmutableDiagnosticList()
    {
        var mutable = new List<HtmlDiagnostic>
        {
            new(
                HtmlDiagnosticSeverity.Warning,
                HtmlDiagnosticCode.UnsafeUri,
                "URI rejetée",
                "Lien rendu sans ancre",
                HtmlDiagnosticConstruction.Uri,
                42),
        };

        var result = new HtmlFragmentResult("<p>x</p>", mutable);
        mutable.Clear();

        Assert.Equal("<p>x</p>", result.Html);
        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal(HtmlDiagnosticSeverity.Warning, diagnostic.Severity);
        Assert.Equal(HtmlDiagnosticCode.UnsafeUri, diagnostic.Code);
        Assert.Equal("URI rejetée", diagnostic.Message);
        Assert.Equal("Lien rendu sans ancre", diagnostic.Action);
        Assert.Equal(HtmlDiagnosticConstruction.Uri, diagnostic.Construction);
        Assert.Equal(42, diagnostic.SourceOffset);
    }

    [Fact]
    public void HtmlFragmentResult_RejectsNullArguments()
    {
        Assert.Throws<ArgumentNullException>(() => new HtmlFragmentResult(null!, Array.Empty<HtmlDiagnostic>()));
        Assert.Throws<ArgumentNullException>(() => new HtmlFragmentResult(string.Empty, null!));
    }
}
