using System.Text;
using Xunit;

namespace Coldwire.Rtf2Html.Internal;

public sealed class RtfStreamCodePageTests
{
    [Theory]
    [InlineData(1251, new byte[] { 0xEF }, "п")]
    [InlineData(932, new byte[] { 0x82, 0xA0 }, "あ")]
    public void RawBytesUseTheDocumentCodePage(int codePage, byte[] text, string expected)
    {
        var prefix = Encoding.ASCII.GetBytes(@"{\rtf1\ansi\ansicpg" + codePage + " ");
        using var stream = new MemoryStream([.. prefix, .. text, (byte)'}']);

        var result = RtfHtmlConverter.Convert(stream);

        Assert.Equal("<p>" + expected + "</p>", result.Html);
        Assert.Empty(result.Diagnostics);
    }
}
