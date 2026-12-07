using Xunit;

namespace Coldwire.Rtf2Html.Internal;

public sealed class HtmlWriterArchitectureTests
{
    [Fact]
    public void HtmlWriterTypes_AreInternalAndIndependentFromForbiddenDependencies()
    {
        var assembly = typeof(HtmlDocument).Assembly;
        var htmlTypes = assembly.GetTypes()
            .Where(type => type.Namespace == "Coldwire.Rtf2Html.Internal" &&
                type.Name.Contains("Html", StringComparison.Ordinal));

        Assert.All(htmlTypes, type =>
        {
            Assert.False(type.IsPublic);
            Assert.DoesNotContain(type.GetMethods(
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.Static |
                System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.NonPublic),
                method => method.Name.Contains("WriteRaw", StringComparison.OrdinalIgnoreCase));
        });

        Assert.DoesNotContain(assembly.GetReferencedAssemblies(),
            reference =>
                reference.Name?.Contains("AngleSharp", StringComparison.OrdinalIgnoreCase) == true ||
                reference.Name?.Contains("QuestPDF", StringComparison.OrdinalIgnoreCase) == true ||
                reference.Name?.Contains("System.Drawing", StringComparison.OrdinalIgnoreCase) == true ||
                reference.Name?.Contains("WinForms", StringComparison.OrdinalIgnoreCase) == true ||
                reference.Name?.Contains("WPF", StringComparison.OrdinalIgnoreCase) == true);
    }

    [Fact]
    public void HtmlWriterContract_DoesNotExposeRawHtmlDocumentOrCssString()
    {
        foreach (var method in typeof(IHtmlFragmentWriter).GetMethods())
        {
            Assert.DoesNotContain(method.GetParameters(), parameter =>
                parameter.ParameterType == typeof(HtmlDocument) ||
                parameter.ParameterType == typeof(string) && parameter.Name is "html");
            Assert.DoesNotContain(method.GetParameters(), parameter =>
                parameter.ParameterType == typeof(string) &&
                parameter.Name?.Contains("style", StringComparison.OrdinalIgnoreCase) == true);
        }
    }
}
