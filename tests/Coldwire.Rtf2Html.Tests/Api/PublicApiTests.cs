using Xunit;

namespace Coldwire.Rtf2Html;

public sealed class PublicApiTests
{
    [Fact]
    public void ExportedTypesAreExactlyTheSpecifiedOnes()
    {
        var exported = typeof(RtfConverter).Assembly.GetExportedTypes().Select(type => type.FullName).OrderBy(name => name, StringComparer.Ordinal);

        Assert.Equal(
            new[]
            {
                "Coldwire.Rtf2Html.RtfConversionException",
                "Coldwire.Rtf2Html.RtfConversionResult",
                "Coldwire.Rtf2Html.RtfConverter",
                "Coldwire.Rtf2Html.RtfDiagnostic",
                "Coldwire.Rtf2Html.RtfDiagnosticCode",
                "Coldwire.Rtf2Html.RtfDiagnosticConstruction",
                "Coldwire.Rtf2Html.RtfDiagnosticSeverity",
            },
            exported);
        Assert.All(
            typeof(RtfConverter).Assembly.GetExportedTypes().Where(type => type.IsClass && !type.IsAbstract),
            type => Assert.Empty(type.GetConstructors()));
    }

    [Fact]
    public void NullThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => RtfConverter.ToHtml(null!));
    }

    [Fact]
    public void EmptyStringGivesAnEmptyFragment()
    {
        var result = RtfConverter.ToHtml(string.Empty);

        Assert.Equal(string.Empty, result.Html);
        Assert.Empty(result.Diagnostics);
    }

    [Theory]
    [InlineData("Bonjour")]
    [InlineData("   ")]
    public void TextWithoutRtfGroupThrowsConversionException(string text)
    {
        Assert.ThrowsAny<RtfConversionException>(() => RtfConverter.ToHtml(text));
    }

    [Fact]
    public void LocalAnomalyKeepsTextAndIsDiagnosed()
    {
        var result = RtfConverter.ToHtml(@"{\rtf1 {Fin");

        Assert.Equal("<p>Fin</p>", result.Html);
        Assert.Equal(RtfDiagnosticCode.UnbalancedGroup, Assert.Single(result.Diagnostics).Code);
    }

    [Theory]
    [InlineData("depth")]
    [InlineData("tokens")]
    [InlineData("size")]
    [InlineData("binary")]
    public void ProtectionLimitsThrowConversionException(string limit)
    {
        var rtf = limit switch
        {
            "depth" => new string('{', 300),
            "tokens" => "{" + string.Concat(Enumerable.Repeat(@"\b", 500_001)) + "}",
            "size" => "{" + new string('a', (16 * 1024 * 1024) + 1) + "}",
            _ => @"{\rtf1\bin99999999999 x}",
        };

        Assert.ThrowsAny<RtfConversionException>(() => RtfConverter.ToHtml(rtf));
    }

    [Fact]
    public void OversizedLayoutValueIsIgnoredWithDiagnostic()
    {
        var result = RtfConverter.ToHtml(@"{\rtf1 a\li99999999999 b\b99999999999 c}");

        Assert.Equal("<p>abc</p>", result.Html);
        Assert.Equal(2, result.Diagnostics.Count);
    }

    [Fact]
    public void BinaryControlInStringKeepsTheFollowingText()
    {
        var result = RtfConverter.ToHtml(@"{\rtf1 a\bin3 xyz fin}");

        Assert.Equal("<p>axyz fin</p>", result.Html);
        Assert.Equal(RtfDiagnosticConstruction.Binary, Assert.Single(result.Diagnostics).Construction);
    }

    [Theory]
    [InlineData("{\\rtf1\\ansi\\ansicpg1252\\deff0\\nouicompat\\deflang1036{\\fonttbl{\\f0\\fnil Calibri;}}\r\n{\\*\\generator Riched20 10.0}\\viewkind4\\uc1 \r\n\\pard\\sa200\\sl276\\slmult1\\f0\\fs22\\lang12 Bonjour\\par\r\n}\r\n")]
    [InlineData("{\\rtf1\\ansi\\ansicpg1252\\deff0\\deflang1036{\\fonttbl{\\f0\\fnil\\fcharset0 Microsoft Sans Serif;}}\r\n\\viewkind4\\uc1\\pard\\f0\\fs17 Bonjour\\par\r\n}\r\n")]
    public void SimpleDocumentHasNoDiagnostic(string rtf)
    {
        var result = RtfConverter.ToHtml(rtf);

        Assert.Equal("<p>Bonjour</p>", result.Html);
        Assert.Empty(result.Diagnostics);
    }

    [Theory]
    [InlineData(@"\cf1")]
    [InlineData(@"\strike")]
    [InlineData(@"\qc")]
    public void VisibleUnrenderedFormattingStaysDiagnosed(string control)
    {
        var result = RtfConverter.ToHtml(@"{\rtf1 " + control + " a}");

        Assert.Equal("<p>a</p>", result.Html);
        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal(RtfDiagnosticSeverity.Info, diagnostic.Severity);
        Assert.Equal(RtfDiagnosticCode.IgnoredFormatting, diagnostic.Code);
    }

    [Fact]
    public void ConcurrentCallsAreIndependent()
    {
        var results = new string[200];
        Parallel.For(0, results.Length, index => results[index] = RtfConverter.ToHtml(@"{\rtf1\ansicpg1251 " + index + @" \'ef}").Html);

        Assert.All(results.Select((html, index) => (html, index)), item => Assert.Equal("<p>" + item.index + " п</p>", item.html));
    }
}
