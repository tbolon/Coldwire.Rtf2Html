using Xunit;

namespace Coldwire.Rtf2Html.Internal;

public sealed class HtmlUriValidatorTests
{
    [Theory]
    [InlineData("https://example.org/a?q=1#x")]
    [InlineData("http://example.org")]
    [InlineData("mailto:test@example.org")]
    [InlineData("/relative/path")]
    [InlineData("relative/path")]
    [InlineData("#section")]
    [InlineData("./image.png")]
    public void HtmlUriValidator_AcceptsSafeLinkUris(string value)
    {
        Assert.True(HtmlUriValidator.TryValidate(
            new HtmlUri(value, HtmlUriContext.Link),
            out var normalized));
        Assert.Equal(value, normalized);
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("vbscript:x")]
    [InlineData("data:text/html,<b>x</b>")]
    [InlineData("file:///tmp/x")]
    [InlineData("blob:https://example.org/id")]
    [InlineData("//example.org/x")]
    [InlineData("\\\\example.org\\x")]
    [InlineData("https://")]
    [InlineData("https://exa mple.org")]
    [InlineData("mailto:foo@example.org?subject=test")]
    [InlineData("relative path")]
    [InlineData("relative\tpath")]
    [InlineData("relative\npath")]
    [InlineData("relative\u0085path")]
    public void HtmlUriValidator_RejectsUnsafeLinkUris(string value)
    {
        Assert.False(HtmlUriValidator.TryValidate(
            new HtmlUri(value, HtmlUriContext.Link),
            out var normalized));
        Assert.Null(normalized);
    }

    [Theory]
    [InlineData("/images/photo.png")]
    [InlineData("/relative/path")]
    [InlineData("./image.png")]
    [InlineData("#section")]
    [InlineData("relative/path")]
    public void HtmlUriValidator_AcceptsSafeImageRelativeUris(string value)
    {
        Assert.True(HtmlUriValidator.TryValidate(
            new HtmlUri(value, HtmlUriContext.Image),
            out var normalized));
        Assert.Equal(value, normalized);
    }

    [Fact]
    public void HtmlUriValidator_ImageRejectsMailtoAndUnsafeSchemes()
    {
        Assert.False(HtmlUriValidator.TryValidate(
            new HtmlUri("mailto:test@example.org", HtmlUriContext.Image),
            out _));
        Assert.False(HtmlUriValidator.TryValidate(
            new HtmlUri("data:image/png;base64,AAAA", HtmlUriContext.Image),
            out _));
        Assert.True(HtmlUriValidator.TryValidate(
            new HtmlUri("/images/photo.png", HtmlUriContext.Image),
            out var normalized));
        Assert.Equal("/images/photo.png", normalized);
    }

    [Theory]
    [InlineData("mailto:")]
    [InlineData("mailto://evil.com")]
    [InlineData("mailto:http://evil.com")]
    [InlineData("mailto:not-an-address")]
    public void HtmlUriValidator_RejectsMalformedMailtoUris(string value)
    {
        Assert.False(HtmlUriValidator.TryValidate(
            new HtmlUri(value, HtmlUriContext.Link),
            out _));
    }
}
