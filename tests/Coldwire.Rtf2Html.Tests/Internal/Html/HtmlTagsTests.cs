using Xunit;

namespace Coldwire.Rtf2Html.Internal;

public sealed class HtmlTagsTests
{
    [Theory]
    [InlineData("Paragraph", "<p>", "</p>")]
    [InlineData("Heading1", "<h1>", "</h1>")]
    [InlineData("Heading2", "<h2>", "</h2>")]
    [InlineData("Heading3", "<h3>", "</h3>")]
    [InlineData("Heading4", "<h4>", "</h4>")]
    [InlineData("Heading5", "<h5>", "</h5>")]
    [InlineData("Heading6", "<h6>", "</h6>")]
    [InlineData("Strong", "<strong>", "</strong>")]
    [InlineData("Emphasis", "<em>", "</em>")]
    [InlineData("Underline", "<u>", "</u>")]
    [InlineData("Link", "<a>", "</a>")]
    [InlineData("OrderedList", "<ol>", "</ol>")]
    [InlineData("UnorderedList", "<ul>", "</ul>")]
    [InlineData("ListItem", "<li>", "</li>")]
    [InlineData("Table", "<table>", "</table>")]
    [InlineData("TableRow", "<tr>", "</tr>")]
    [InlineData("TableHeaderCell", "<th>", "</th>")]
    [InlineData("TableCell", "<td>", "</td>")]
    public void HtmlTag_FixedTagMatchesExpectedStrings(string name, string open, string close)
    {
        var tag = name switch
        {
            "Paragraph" => HtmlTags.Paragraph,
            "Heading1" => HtmlTags.Heading1,
            "Heading2" => HtmlTags.Heading2,
            "Heading3" => HtmlTags.Heading3,
            "Heading4" => HtmlTags.Heading4,
            "Heading5" => HtmlTags.Heading5,
            "Heading6" => HtmlTags.Heading6,
            "Strong" => HtmlTags.Strong,
            "Emphasis" => HtmlTags.Emphasis,
            "Underline" => HtmlTags.Underline,
            "Link" => HtmlTags.Link,
            "OrderedList" => HtmlTags.OrderedList,
            "UnorderedList" => HtmlTags.UnorderedList,
            "ListItem" => HtmlTags.ListItem,
            "Table" => HtmlTags.Table,
            "TableRow" => HtmlTags.TableRow,
            "TableHeaderCell" => HtmlTags.TableHeaderCell,
            "TableCell" => HtmlTags.TableCell,
            _ => throw new ArgumentOutOfRangeException(nameof(name)),
        };

        Assert.Equal(name, tag.Name);
        Assert.Equal(open, tag.Open);
        Assert.Equal(close, tag.Close);
    }

    [Fact]
    public void HtmlTags_LineBreakUsesExactEmptyElement()
    {
        Assert.Equal("<br />", HtmlTags.LineBreak.Empty);
        Assert.Equal(string.Empty, HtmlTags.LineBreak.Open);
        Assert.Equal(string.Empty, HtmlTags.LineBreak.Close);
    }

    [Fact]
    public void HtmlTags_AllFixedTagsPairOpenAndClose()
    {
        HtmlTag[] fixedTags =
        [
            HtmlTags.Paragraph,
            HtmlTags.Heading1,
            HtmlTags.Heading2,
            HtmlTags.Heading3,
            HtmlTags.Heading4,
            HtmlTags.Heading5,
            HtmlTags.Heading6,
            HtmlTags.Strong,
            HtmlTags.Emphasis,
            HtmlTags.Underline,
            HtmlTags.Link,
            HtmlTags.OrderedList,
            HtmlTags.UnorderedList,
            HtmlTags.ListItem,
            HtmlTags.Table,
            HtmlTags.TableRow,
            HtmlTags.TableHeaderCell,
            HtmlTags.TableCell,
        ];

        Assert.All(fixedTags, tag =>
        {
            Assert.False(string.IsNullOrEmpty(tag.Open));
            Assert.False(string.IsNullOrEmpty(tag.Close));
            var tagName = tag.Open.Substring(1, tag.Open.Length - 2);
            Assert.Equal("</" + tagName + ">", tag.Close);
        });
    }

    [Theory]
    [InlineData(1, "<h1>", "</h1>")]
    [InlineData(2, "<h2>", "</h2>")]
    [InlineData(3, "<h3>", "</h3>")]
    [InlineData(4, "<h4>", "</h4>")]
    [InlineData(5, "<h5>", "</h5>")]
    [InlineData(6, "<h6>", "</h6>")]
    public void HtmlTags_GetHeadingReturnsOnlyRequestedLevel(int level, string open, string close)
    {
        var tag = HtmlTags.GetHeading(level);

        Assert.Equal(open, tag.Open);
        Assert.Equal(close, tag.Close);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    public void HtmlTags_GetHeadingRejectsOutsideLevels(int level)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => HtmlTags.GetHeading(level));
    }

    [Fact]
    public void HtmlTags_IsInternalAndHasNoMutableCollectionFields()
    {
        Assert.False(typeof(HtmlTags).IsPublic);
        Assert.False(typeof(HtmlTag).IsPublic);

        Assert.DoesNotContain(typeof(HtmlTags).GetFields(
            System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.Static |
            System.Reflection.BindingFlags.Public |
            System.Reflection.BindingFlags.NonPublic),
            field => typeof(System.Collections.IDictionary).IsAssignableFrom(field.FieldType) ||
                     field.FieldType.IsGenericType &&
                     (field.FieldType.GetGenericTypeDefinition() == typeof(System.Collections.Generic.List<>) ||
                      field.FieldType.GetGenericTypeDefinition() == typeof(System.Collections.Generic.IList<>)));
    }
}
