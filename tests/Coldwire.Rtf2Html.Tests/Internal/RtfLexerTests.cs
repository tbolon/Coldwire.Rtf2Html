using Coldwire.Rtf2Html.Internal;
using System.Text;
using Xunit;
namespace Coldwire.Rtf2Html.Internal;

public sealed class RtfLexerTests
{
    [Fact]
    public void RtfLexer_ReadsGroupsControlWordsAndText()
    {
        var source = new RtfSource(@"{\rtf1\ansi Bonjour}");
        var lexer = new RtfLexer(source);

        var tokens = lexer.ReadAll().ToArray();

        Assert.Equal(RtfTokenKind.GroupStart, tokens[0].Kind);
        Assert.Equal(RtfTokenKind.ControlWord, tokens[1].Kind);
        Assert.Equal("rtf", Assert.IsType<RtfControlWordToken>(tokens[1]).Name);
        Assert.Equal(1, Assert.IsType<RtfControlWordToken>(tokens[1]).Value);
        Assert.Contains(tokens, token =>
            token is RtfTextToken textToken &&
            textToken.Text == "Bonjour");
        Assert.Equal(RtfTokenKind.GroupEnd, tokens[^1].Kind);
    }

    [Fact]
    public void RtfLexer_ReadsHexControlSymbol()
    {
        var source = new RtfSource(@"\'e9");
        var lexer = new RtfLexer(source);

        var token = Assert.Single(lexer.ReadAll());

        var symbol = Assert.IsType<RtfControlSymbolToken>(token);
        Assert.Equal('\'', symbol.Symbol);
        Assert.Equal(0xe9, symbol.HexValue);
    }

    [Fact]
    public void RtfLexer_ReadsExactAsciiBinaryPayload()
    {
        var bytes = Encoding.ASCII.GetBytes(@"{\rtf1\ansi{\*\unknown\bin8 ABCDEFGH}Fin}");
        using var stream = new MemoryStream(bytes);
        var lexer = new RtfLexer(new RtfSource(stream));

        var tokens = lexer.ReadAll().ToArray();
        var binary = Assert.Single(tokens.OfType<RtfBinaryToken>());

        Assert.Equal("ABCDEFGH", System.Text.Encoding.UTF8.GetString(binary.Data));
        Assert.Contains(tokens, token =>
            token is RtfTextToken textToken &&
            textToken.Text == "Fin");
    }

    [Fact]
    public void RtfLexer_DoesNotDisposeTextReader()
    {
        using var reader = new StringReader(@"{\rtf1}");
        var lexer = new RtfLexer(new RtfSource(reader));

        _ = lexer.ReadAll().ToArray();

        Assert.Equal(-1, reader.Read());
    }

    [Fact]
    public void RtfLexer_ReadsExactBinaryBytesFromStream()
    {
        var rtf = Encoding.UTF8.GetBytes(@"{\rtf1\ansi{\*\unknown\bin8 ");
        var payload = new byte[] { 0xff, 0xfe, 0x00, 0x81, 0x82, 0x83, 0x84, 0x85 };
        var suffix = Encoding.UTF8.GetBytes("}Fin}");
        var bytes = rtf.Concat(payload).Concat(suffix).ToArray();
        using var stream = new MemoryStream(bytes);
        var lexer = new RtfLexer(new RtfSource(stream));

        var binary = Assert.Single(lexer.ReadAll().OfType<RtfBinaryToken>());

        Assert.Equal(payload, binary.Data);
    }

    [Fact]
    public void RtfLexer_TruncatedTextReaderBinaryThrowsRtfParseException()
    {
        using var reader = new StringReader(@"{\rtf1\ansi\bin8 abc}");
        var lexer = new RtfLexer(new RtfSource(reader));

        Assert.Throws<RtfParseException>(
            () => lexer.ReadAll().ToArray());
    }

    [Fact]
    public void RtfLexer_StreamOffsetsUseBytePositions()
    {
        var bytes = Encoding.UTF8.GetBytes(@"{\rtf1\ansi café");
        var suffix = Encoding.ASCII.GetBytes(@"\unknown}");
        using var stream = new MemoryStream(bytes.Concat(suffix).ToArray());
        var lexer = new RtfLexer(new RtfSource(stream));

        var unknown = lexer.ReadAll()
            .OfType<RtfControlWordToken>()
            .Single(token => token.Name == "unknown");

        Assert.True(unknown.SourceOffset >= Encoding.UTF8.GetByteCount(@"{\rtf1\ansi caf"));
    }

    [Fact]
    public void RtfLexer_BinControlOffsetUsesCapturedBinaryControlBytePosition()
    {
        var prefix = Encoding.UTF8.GetBytes(@"{\rtf1\ansi café ");
        var control = Encoding.ASCII.GetBytes(@"\bin3");
        var payload = new byte[] { 0xff, 0xfe, 0x80 };
        var suffix = Encoding.ASCII.GetBytes("}Fin}");
        using var stream = new MemoryStream(prefix.Concat(control).Concat(payload).Concat(suffix).ToArray());
        var lexer = new RtfLexer(new RtfSource(stream));

        var tokens = lexer.ReadAll().ToArray();
        var bin = Assert.Single(tokens.OfType<RtfControlWordToken>(), token => token.Name == "bin");
        var binary = Assert.Single(tokens.OfType<RtfBinaryToken>());

        var expectedOffset = prefix.Length;
        Assert.Equal(expectedOffset, bin.SourceOffset);
        Assert.Equal(expectedOffset, binary.SourceOffset);
    }

    [Fact]
    public void RtfLexer_NumericOverflowUsesTypedLimitException()
    {
        var source = new RtfSource(@"{\rtf1\ansi\u999999999999999999}");
        var lexer = new RtfLexer(source);

        Assert.Throws<RtfLimitException>(
            () => lexer.ReadAll().ToArray());
    }
}
