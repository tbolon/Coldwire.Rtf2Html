using Xunit;

namespace Coldwire.Rtf2Html.Internal;

public sealed class HtmlEncodersTests
{
    [Fact]
    public void HtmlEncoders_EncodeTextSeparatelyFromAttributes()
    {
        var text = HtmlEncoders.EncodeText("&<>\"'", out var invalidTextCount);
        var attribute = HtmlEncoders.EncodeAttribute("&\"'<>\u0001", out var invalidAttributeCount);

        Assert.Equal("&amp;&lt;&gt;\"'", text);
        Assert.Equal(0, invalidTextCount);
        Assert.Equal("&amp;&quot;&#39;&lt;&gt;", attribute);
        Assert.Equal(1, invalidAttributeCount);
    }

    [Fact]
    public void HtmlEncoders_PreserveValidUnicodeAndReplaceInvalidCharacters()
    {
        var text = HtmlEncoders.EncodeText("\r\n\t\u0000\uD800é😀", out var invalidCount);

        Assert.Equal("\r\n\t��é😀", text);
        Assert.Equal(2, invalidCount);
    }

    [Fact]
    public void HtmlEncoders_IsInvalidTextCharacterHandlesControlsAndSurrogates()
    {
        Assert.True(HtmlEncoders.IsInvalidTextCharacter('\u0000'));
        Assert.True(HtmlEncoders.IsInvalidTextCharacter('\uD800'));
        Assert.True(HtmlEncoders.IsInvalidTextCharacter('\uDC00'));
        Assert.False(HtmlEncoders.IsInvalidTextCharacter('\u0009'));
        Assert.False(HtmlEncoders.IsInvalidTextCharacter('é'));
    }
}
