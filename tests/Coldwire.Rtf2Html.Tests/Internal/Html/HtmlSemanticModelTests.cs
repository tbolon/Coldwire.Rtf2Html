using Xunit;

namespace Coldwire.Rtf2Html.Internal;

public sealed class HtmlSemanticModelTests
{
    [Fact]
    public void HtmlDocument_RejectsNullRootBlock()
    {
        Assert.Throws<ArgumentException>(() => new HtmlDocument(new HtmlBlock[] { null! }));
    }

    [Fact]
    public void HtmlHeading_AcceptsOnlyLevelsOneThroughSix()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new HtmlHeading(0, Array.Empty<HtmlInline>()));
        Assert.Throws<ArgumentOutOfRangeException>(() => new HtmlHeading(7, Array.Empty<HtmlInline>()));
    }
}
