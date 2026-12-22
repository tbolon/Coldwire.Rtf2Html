using Xunit;

namespace Coldwire.Rtf2Html;

/// <summary>
/// Réduction du bruit : mise en forme ignorée en <c>Info</c>, regroupée, sans toucher aux vraies pertes.
/// </summary>
public sealed class DiagnosticNoiseTests
{
    [Fact]
    public void EnumValuesAreFrozenAndSeverityFollowsGravity()
    {
        Assert.Equal(0, (int)RtfDiagnosticSeverity.Info);
        Assert.Equal(1, (int)RtfDiagnosticSeverity.Warning);
        Assert.Equal(2, (int)RtfDiagnosticSeverity.Error);
        Assert.True(RtfDiagnosticSeverity.Info < RtfDiagnosticSeverity.Warning);
        Assert.True(RtfDiagnosticSeverity.Warning < RtfDiagnosticSeverity.Error);

        Assert.Equal(0, (int)RtfDiagnosticCode.UnsupportedConstruction);
        Assert.Equal(1, (int)RtfDiagnosticCode.TextDegradation);
        Assert.Equal(2, (int)RtfDiagnosticCode.UnbalancedGroup);
        Assert.Equal(3, (int)RtfDiagnosticCode.UnknownCodePage);
        Assert.Equal(4, (int)RtfDiagnosticCode.IgnoredFormatting);
    }

    [Theory]
    [InlineData(@"\cf1")]
    [InlineData(@"\strike")]
    [InlineData(@"\qc")]
    [InlineData(@"\qj")]
    [InlineData(@"\li720")]
    [InlineData(@"\fi-360")]
    [InlineData(@"\super")]
    [InlineData(@"\brdrs")]
    [InlineData(@"\clbrdrt")]
    [InlineData(@"\trpaddl")]
    public void IgnoredFormattingIsInformationalAndKeepsTheText(string control)
    {
        var result = RtfConverter.ToHtml(@"{\rtf1 " + control + " a}");

        Assert.Equal("<p>a</p>", result.Html);
        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal(RtfDiagnosticSeverity.Info, diagnostic.Severity);
        Assert.Equal(RtfDiagnosticCode.IgnoredFormatting, diagnostic.Code);
        Assert.Equal(RtfDiagnosticConstruction.ControlWord, diagnostic.Construction);
        Assert.Equal(1, diagnostic.Occurrences);
    }

    [Theory]
    [InlineData(@"\cf0")]
    [InlineData(@"\li0")]
    [InlineData(@"\strike0")]
    [InlineData(@"\plain")]
    [InlineData(@"\pard")]
    public void ResetToDefaultIsSilent(string control)
    {
        var result = RtfConverter.ToHtml(@"{\rtf1 " + control + " a}");

        Assert.Equal("<p>a</p>", result.Html);
        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public void RepeatedConstructionIsGroupedOnItsFirstOccurrence()
    {
        var rtf = @"{\rtf1 \cf1 a\cf2 b\cf1 c\strike d\cf1 e}";
        var result = RtfConverter.ToHtml(rtf);

        Assert.Equal("<p>abcde</p>", result.Html);
        Assert.Equal(2, result.Diagnostics.Count);
        var color = result.Diagnostics[0];
        Assert.Equal(RtfDiagnosticSeverity.Info, color.Severity);
        Assert.Equal(4, color.Occurrences);
        Assert.Equal(rtf.IndexOf(@"\cf1", StringComparison.Ordinal), color.SourceOffset);
        Assert.Contains("strike", result.Diagnostics[1].Message);
        Assert.Equal(1, result.Diagnostics[1].Occurrences);
    }

    [Fact]
    public void GroupingIgnoresTheCaseOfTheControlWord()
    {
        var rtf = @"{\rtf1 \cf1 a\CF2 b}";
        var result = RtfConverter.ToHtml(rtf);

        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal(2, diagnostic.Occurrences);
        Assert.Equal(rtf.IndexOf(@"\cf1", StringComparison.Ordinal), diagnostic.SourceOffset);
    }

    [Theory]
    [InlineData(@"\brdrmadeup")]
    [InlineData(@"\trspmadeup")]
    [InlineData(@"\clbrdrmadeup")]
    [InlineData(@"\trpaddmadeup")]
    public void UnknownWordOfAFormattingFamilyStaysAWarning(string control)
    {
        var result = RtfConverter.ToHtml(@"{\rtf1 a" + control + " b}");

        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal(RtfDiagnosticSeverity.Warning, diagnostic.Severity);
        Assert.Equal(RtfDiagnosticCode.UnsupportedConstruction, diagnostic.Code);
    }

    [Fact]
    public void DoubleStrikethroughIsInformationalAndItsResetSilent()
    {
        var on = RtfConverter.ToHtml(@"{\rtf1 \strikedl a}");
        var off = RtfConverter.ToHtml(@"{\rtf1 \strikedl0 a}");

        Assert.Equal(RtfDiagnosticSeverity.Info, Assert.Single(on.Diagnostics).Severity);
        Assert.Empty(off.Diagnostics);
    }

    [Fact]
    public void WarningsAndErrorsAreNeverGrouped()
    {
        var result = RtfConverter.ToHtml(@"{\rtf1 a\foo b\foo c\'zz d\'zz}");

        var warnings = result.Diagnostics.Where(diagnostic => diagnostic.Severity >= RtfDiagnosticSeverity.Warning).ToList();
        Assert.Equal(4, warnings.Count);
        Assert.All(warnings, diagnostic => Assert.Equal(1, diagnostic.Occurrences));
    }

    [Fact]
    public void UnknownControlWordStaysAWarning()
    {
        var result = RtfConverter.ToHtml(@"{\rtf1 \motinconnu a}");

        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal(RtfDiagnosticSeverity.Warning, diagnostic.Severity);
        Assert.Equal(RtfDiagnosticCode.UnsupportedConstruction, diagnostic.Code);
    }

    [Fact]
    public void ImageStaysAWarningAndItsPropertiesAddNothing()
    {
        var result = RtfConverter.ToHtml(@"{\rtf1 a{\pict\pngblip\picw10\pich10\picwgoal100\pichgoal100 89504e47}b}");

        Assert.Equal("<p>ab</p>", result.Html);
        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal(RtfDiagnosticSeverity.Warning, diagnostic.Severity);
        Assert.Equal(RtfDiagnosticCode.UnsupportedConstruction, diagnostic.Code);
    }

    [Fact]
    public void LinkFieldKeepsItsVisibleTextAsInformation()
    {
        var result = RtfConverter.ToHtml(@"{\rtf1 Voir {\field{\*\fldinst{HYPERLINK https://example.org }}{\fldrslt{le lien}}} fin}");

        Assert.Equal("<p>Voir le lien fin</p>", result.Html);
        Assert.All(result.Diagnostics, diagnostic => Assert.Equal(RtfDiagnosticSeverity.Info, diagnostic.Severity));
        Assert.Equal(3, result.Diagnostics.Count);
    }

    [Fact]
    public void TableStructureIsInformational()
    {
        var result = RtfConverter.ToHtml(@"{\rtf1 \trowd\trgaph108\cellx2000\cellx4000\intbl a\cell b\cell\row}");

        Assert.All(result.Diagnostics, diagnostic => Assert.Equal(RtfDiagnosticSeverity.Info, diagnostic.Severity));
        Assert.Contains("a", result.Html);
        Assert.Contains("b", result.Html);
        Assert.Equal(2, result.Diagnostics.Single(diagnostic => diagnostic.Message.EndsWith("cellx", StringComparison.Ordinal)).Occurrences);
    }

    [Fact]
    public void NativeBulletDescriptorIsOneInformationAndKeepsTheFallbackText()
    {
        var result = RtfConverter.ToHtml(@"{\rtf1\ansi{\fonttbl{\f2\fnil\fcharset2 Symbol;}}{\pntext\f2\'B7\tab}{\*\pn\pnlvlblt\pnf2\pnindent0{\pntxtb\'B7}}point\par}");

        Assert.Contains("point", result.Html);
        Assert.All(result.Diagnostics, diagnostic => Assert.Equal(RtfDiagnosticSeverity.Info, diagnostic.Severity));
        Assert.Equal(2, result.Diagnostics.Count);
    }

    [Fact]
    public void OrdinaryRichEditDocumentHasNoWarningOrError()
    {
        var rtf = "{\\rtf1\\ansi\\ansicpg1252\\deff0\\nouicompat\\deflang1036{\\fonttbl{\\f0\\fnil\\fcharset0 Segoe UI;}}\r\n"
            + "{\\colortbl ;\\red0\\green0\\blue0;}\r\n{\\*\\generator Riched20 10.0.26100}\\viewkind4\\uc1 \r\n"
            + "\\pard\\cf1\\f0\\fs18 Bonjour\\cf0\\par\r\n}\r\n";
        var result = RtfConverter.ToHtml(rtf);

        Assert.Equal("<p>Bonjour</p>", result.Html);
        Assert.DoesNotContain(result.Diagnostics, diagnostic => diagnostic.Severity >= RtfDiagnosticSeverity.Warning);
        Assert.Single(result.Diagnostics);
    }
}
