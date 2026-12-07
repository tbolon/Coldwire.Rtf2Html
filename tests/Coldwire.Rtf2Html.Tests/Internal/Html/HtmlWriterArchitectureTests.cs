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

        Assert.DoesNotContain(typeof(IHtmlFragmentWriter).GetMethods(),
            method => method.Name is "WriteTheadStart" or "WriteTheadEnd" or "WriteTbodyStart" or "WriteTbodyEnd");
    }

    [Fact]
    public void DirectHtmlFragmentWriter_DoesNotUseFrequentTagConcatenations()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null &&
            !File.Exists(Path.Combine(directory.FullName, "Coldwire.Rtf2Html.slnx")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        var sourcePath = Path.Combine(
            directory!.FullName,
            "src",
            "Coldwire.Rtf2Html",
            "Internal",
            "Html",
            "DirectHtmlFragmentWriter.cs");
        var source = File.ReadAllText(sourcePath);

        Assert.DoesNotContain("\"<\" + tag + \">\"", source);
        Assert.DoesNotContain("\"</\" + tag + \">\"", source);
        Assert.DoesNotContain("\"h\" + level.ToString(", source);
        Assert.DoesNotContain("new List<string>", source);
    }

    [Fact]
    public void HtmlWriterTypes_AreDocumentedInXml()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null &&
            !File.Exists(Path.Combine(directory.FullName, "Coldwire.Rtf2Html.slnx")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        var xmlPath = Path.Combine(
            directory!.FullName,
            "src",
            "Coldwire.Rtf2Html",
            "bin",
            new DirectoryInfo(AppContext.BaseDirectory).Parent!.Name,
            "net8.0",
            "Coldwire.Rtf2Html.xml");

        Assert.True(File.Exists(xmlPath), "The net8.0 XML documentation file is missing.");
        var xml = File.ReadAllText(xmlPath);

        foreach (var typeName in new[]
        {
            "IHtmlFragmentWriter",
            "DirectHtmlFragmentWriter",
            "HtmlEncoders",
            "HtmlUriValidator",
            "HtmlDiagnostic",
            "HtmlFragmentResult",
            "HtmlTags",
            "HtmlTag",
        })
        {
            Assert.Contains(
                $"T:Coldwire.Rtf2Html.Internal.{typeName}",
                xml);
        }
    }
}
