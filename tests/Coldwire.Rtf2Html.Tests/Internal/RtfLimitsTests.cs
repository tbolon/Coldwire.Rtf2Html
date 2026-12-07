using Coldwire.Rtf2Html.Internal;
using Xunit;
namespace Coldwire.Rtf2Html.Internal;

public sealed class RtfLimitsTests
{
    [Fact]
    public void RtfLimitException_StreamAndTokenLimitsRemainTyped()
    {
        Assert.Throws<RtfLimitException>(() =>
            RtfParser.Parse(new RtfSource(
                new MemoryStream(new byte[(16 * 1024 * 1024) + 1]))));
        Assert.Throws<RtfLimitException>(() =>
            RtfParser.Parse(new RtfSource(
                new string('{', 257) + new string('}', 257))));
        Assert.Throws<RtfLimitException>(() =>
            _ = new RtfLexer(new RtfSource(
                string.Concat(Enumerable.Repeat("{}", 500001))))
                .ReadAll()
                .ToArray());
    }

    [Fact]
    public void RtfParser_StreamOverTemporarySizeLimitThrowsLimitException()
    {
        var stream = new MemoryStream(new byte[(16 * 1024 * 1024) + 1]);

        Assert.Throws<RtfLimitException>(
            () => RtfParser.Parse(new RtfSource(stream)));
    }

    [Fact]
    public void RtfParser_DepthOverTemporaryLimitThrowsLimitException()
    {
        var rtf = new string('{', 257) + new string('}', 257);

        Assert.Throws<RtfLimitException>(
            () => RtfParser.Parse(new RtfSource(rtf)));
    }

    [Fact]
    public void RtfLexer_TokenCountOverTemporaryLimitThrowsLimitException()
    {
        var rtf = string.Concat(Enumerable.Repeat("{}", 500001));
        var source = new RtfSource(rtf);
        var lexer = new RtfLexer(source);

        Assert.Throws<RtfLimitException>(
            () => _ = lexer.ReadAll().ToArray());
    }

    [Fact]
    public void RtfLimitException_InheritsRtfParseException()
    {
        var exception = new RtfLimitException("test limit");

        Assert.IsAssignableFrom<RtfParseException>(exception);
    }
}
