using System.Reflection;
using System.Text;
using Xunit;
using Coldwire.Rtf2Html.Internal;

namespace Coldwire.Rtf2Html;

public sealed class AssemblyTests
{
    [Fact]
    public void LibraryAssembly_IsAvailable()
    {
        var assembly = global::System.Reflection.Assembly.Load("Coldwire.Rtf2Html");

        Assert.Equal("Coldwire.Rtf2Html", assembly.GetName().Name);
    }

    [Fact]
    public void RtfSource_FromStringExposesReader()
    {
        var source = new RtfSource(@"{\rtf1\ansi Bonjour}");

        Assert.Equal(@"{\rtf1\ansi Bonjour}", source.Reader.ReadToEnd());
    }

    [Fact]
    public void RtfSource_FromTextReaderExposesReader()
    {
        using var reader = new StringReader(@"{\rtf1\ansi Bonjour}");
        var source = new RtfSource(reader);

        Assert.Equal(@"{\rtf1\ansi Bonjour}", source.Reader.ReadToEnd());
        Assert.True(reader.Read() == -1);
    }

    [Fact]
    public void RtfSource_FromStreamLeavesStreamOpen()
    {
        var bytes = Encoding.UTF8.GetBytes(@"{\rtf1\ansi Bonjour}");
        using var stream = new MemoryStream(bytes);
        var source = new RtfSource(stream);

        Assert.Equal(@"{\rtf1\ansi Bonjour}", source.Reader.ReadToEnd());
        Assert.True(stream.CanRead);
    }

    [Fact]
    public void RtfStreamReader_SkipsBytesBeforeFirstGroup()
    {
        var bytes = Encoding.ASCII.GetBytes("preamble" + @"{\rtf1\ansi Bonjour}");
        using var stream = new MemoryStream(bytes);
        using var reader = new RtfStreamReader(stream, bufferSize: 4);

        Assert.Equal(@"{\rtf1\ansi Bonjour}", reader.ReadToEnd());
    }

    [Fact]
    public void RtfStreamReader_SplitsUtf8SequenceAcrossBuffers()
    {
        var bytes = Encoding.UTF8.GetBytes(@"{\rtf1\ansi café}");
        using var stream = new MemoryStream(bytes);
        using var reader = new RtfStreamReader(stream, bufferSize: 2);
        reader.Encoding = Encoding.UTF8;
        var text = new StringBuilder();
        int character;

        while ((character = reader.Read()) != -1)
        {
            text.Append((char)character);
        }

        Assert.Equal(@"{\rtf1\ansi café}", text.ToString());
    }

    [Fact]
    public void RtfStreamReader_ValidReplacementDoesNotCreateDecoderFallbackDiagnostic()
    {
        var prefix = Encoding.ASCII.GetBytes(@"{");
        var replacement = new byte[] { 0xef, 0xbf, 0xbd };
        var suffix = Encoding.ASCII.GetBytes("}");
        using var stream = new MemoryStream(prefix.Concat(replacement).Concat(suffix).ToArray());
        using var reader = new RtfStreamReader(stream, bufferSize: 1);
        reader.Encoding = Encoding.UTF8;

        _ = reader.ReadToEnd();

        Assert.DoesNotContain(reader.Diagnostics, diagnostic =>
            diagnostic.Code == RtfDiagnosticCode.TextDegradation);
    }

    [Fact]
    public void RtfStreamReader_MalformedReplacementCreatesDecoderFallbackDiagnostic()
    {
        var prefix = Encoding.ASCII.GetBytes(@"{");
        var malformed = new byte[] { 0xe2, 0x28, 0xa1 };
        var suffix = Encoding.ASCII.GetBytes("}");
        using var stream = new MemoryStream(prefix.Concat(malformed).Concat(suffix).ToArray());
        using var reader = new RtfStreamReader(stream, bufferSize: 1);
        reader.Encoding = Encoding.UTF8;

        _ = reader.ReadToEnd();

        Assert.Contains(reader.Diagnostics, diagnostic =>
            diagnostic.Code == RtfDiagnosticCode.TextDegradation &&
            diagnostic.Construction == RtfDiagnosticConstruction.Stream);
    }

    [Fact]
    public void RtfStreamReader_IncompleteUtf8LeadByteDoesNotConsumeStructuralSyntax()
    {
        var bytes = Encoding.UTF8.GetBytes(@"{\rtf1 ");
        var suffix = Encoding.ASCII.GetBytes(@"\ansi}");
        using var stream = new MemoryStream(bytes.Concat(new byte[] { 0xe2 }).Concat(suffix).ToArray());
        using var reader = new RtfStreamReader(stream, bufferSize: 1);
        reader.Encoding = Encoding.UTF8;

        var text = reader.ReadToEnd();

        Assert.Equal("{\\rtf1 �\\ansi}", text);
        Assert.Contains(reader.Diagnostics, diagnostic =>
            diagnostic.Code == RtfDiagnosticCode.TextDegradation);
    }

    [Fact]
    public void RtfStreamReader_IncompleteUtf8AtEofFinalizesOnceAndEnds()
    {
        var bytes = Encoding.ASCII.GetBytes(@"{\rtf1\ansi\ansicpg65001 caf")
            .Concat(new byte[] { 0xe2 })
            .ToArray();
        using var stream = new MemoryStream(bytes);
        var source = new RtfSource(stream);
        ((RtfStreamReader)source.Reader).Encoding = Encoding.UTF8;
        var lexer = new RtfLexer(source);

        var tokens = lexer.ReadAll().ToArray();
        var diagnosticCount = ((RtfStreamReader)source.Reader).Diagnostics.Count(
            diagnostic => diagnostic.Code == RtfDiagnosticCode.TextDegradation);

        Assert.Contains(tokens.OfType<RtfTextToken>(), token =>
            token.Text.EndsWith("\uFFFD", StringComparison.Ordinal));
        Assert.Equal(-1, source.Reader.Read());
        Assert.Equal(-1, source.Reader.Peek());
        Assert.Equal(1, diagnosticCount);
        Assert.Equal(
            diagnosticCount,
            ((RtfStreamReader)source.Reader).Diagnostics.Count(
                diagnostic => diagnostic.Code == RtfDiagnosticCode.TextDegradation));
    }

    [Fact]
    public void RtfStreamReader_InvalidUtf8ContinuationRequeuesOffendingAscii()
    {
        var bytes = Encoding.ASCII.GetBytes(@"{\rtf1 ")
            .Concat(new byte[] { 0xe2, (byte)'A' })
            .Concat(Encoding.ASCII.GetBytes("}"))
            .ToArray();
        using var stream = new MemoryStream(bytes);
        using var reader = new RtfStreamReader(stream, bufferSize: 1);
        reader.Encoding = Encoding.UTF8;

        var text = reader.ReadToEnd();

        Assert.Equal("{\\rtf1 \uFFFDA}", text);
    }
}
